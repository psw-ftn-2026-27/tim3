using System.Net;
using System.Web;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Shared.Infrastructure.ExternalServices;
using Xunit;

namespace Maps.Tests.Unit;

public class ExternalServiceTests
{
    private const string Name = "Example";
    private const string Key = "secret-key-4f1c9a";

    [Theory]
    [InlineData("Header", "X-Api-Key")]
    [InlineData("Query", "api_key")]
    public async Task Key_travels_where_the_configuration_says_and_no_log_contains_it(string authentication, string keyName)
    {
        var settings = KeyedSettings(authentication, keyName);
        settings[$"ExternalServices:{Name}:ApiKey"] = Key;
        // A transient failure first, so the retry writes its own logs too.
        var network = new FakeHttpHandler([HttpStatusCode.ServiceUnavailable, HttpStatusCode.OK], "found");
        var logs = new CapturedLogs();
        var service = ExternalServiceTestHost.Client<IExampleService, ExampleService>(Name, settings, network, logs: logs);

        await service.FindAsync("novi-sad");

        var request = network.LastRequest!;
        var sentKey = authentication == "Header"
            ? request.Headers.GetValues(keyName).Single()
            : HttpUtility.ParseQueryString(request.RequestUri!.Query)[keyName];
        sentKey.Should().Be(Key);
        logs.Entries.Should().NotBeEmpty();
        logs.Entries.Should().NotContain(entry => entry.Contains(Key));
    }

    [Fact]
    public async Task Optional_service_without_a_key_is_not_configured_and_sends_nothing()
    {
        var network = new FakeHttpHandler(HttpStatusCode.OK, "found");
        var service = ExternalServiceTestHost.Client<IExampleService, ExampleService>(
            Name, KeyedSettings("Query", "api_key"), network);

        var result = await service.FindAsync("novi-sad");

        result.Should().Be(ExternalServiceResult<string>.Unavailable(ExternalServiceUnavailableReason.NotConfigured));
        network.Calls.Should().Be(0);
    }

    [Fact]
    public async Task Server_does_not_start_when_a_required_service_has_no_key()
    {
        var settings = KeyedSettings("Header", "X-Api-Key");
        settings[$"ExternalServices:{Name}:Required"] = "true";
        using var host = new HostBuilder()
            .ConfigureServices(services => ExternalServiceTestHost.Register<IExampleService, ExampleService>(
                services, Name, settings, new FakeHttpHandler(HttpStatusCode.OK, "")))
            .Build();

        var starting = () => host.StartAsync();

        // The message is what the team member sees, so it must name the service.
        await starting.Should().ThrowAsync<OptionsValidationException>().WithMessage($"*{Name}*");
    }

    [Theory]
    [InlineData(HttpStatusCode.ServiceUnavailable, ExternalServiceOutcome.Success, 2)]
    [InlineData(HttpStatusCode.RequestTimeout, ExternalServiceOutcome.Success, 2)]
    [InlineData(HttpStatusCode.TooManyRequests, ExternalServiceOutcome.Success, 2)]
    [InlineData(HttpStatusCode.NotFound, ExternalServiceOutcome.NoResult, 1)]
    [InlineData(HttpStatusCode.Forbidden, ExternalServiceOutcome.Unavailable, 1)]
    public async Task Transient_failure_is_retried_until_the_call_succeeds_and_a_rejected_request_is_not_retried(
        HttpStatusCode firstAnswer, ExternalServiceOutcome outcome, int requests)
    {
        var network = new FakeHttpHandler([firstAnswer, HttpStatusCode.OK], "found");
        var service = ExternalServiceTestHost.Client<IExampleService, ExampleService>(
            Name, ExternalServiceTestHost.Settings(Name), network);

        var result = await service.FindAsync("novi-sad");

        result.Outcome.Should().Be(outcome);
        network.Calls.Should().Be(requests);
    }

    [Fact]
    public async Task Second_request_in_the_same_second_waits_and_leaves_only_when_the_second_is_over()
    {
        var settings = ExternalServiceTestHost.Settings(Name);
        settings[$"ExternalServices:{Name}:Limits:RequestsPerSecond"] = "1";
        var network = new FakeHttpHandler(HttpStatusCode.OK, "found");
        var time = new ManualTimeProvider();
        var service = ExternalServiceTestHost.Client<IExampleService, ExampleService>(Name, settings, network, time);
        await service.FindAsync("novi-sad");

        var second = service.FindAsync("beograd");

        network.Calls.Should().Be(1);
        time.Advance(TimeSpan.FromMilliseconds(999));
        network.Calls.Should().Be(1);
        time.Advance(TimeSpan.FromMilliseconds(1));
        var result = await second.WaitAsync(TimeSpan.FromSeconds(5));
        result.Outcome.Should().Be(ExternalServiceOutcome.Success);
        network.Calls.Should().Be(2);
    }

    [Fact]
    public async Task Call_after_the_daily_quota_is_spent_is_refused_for_the_quota_and_sends_nothing()
    {
        var settings = ExternalServiceTestHost.Settings(Name);
        settings[$"ExternalServices:{Name}:Limits:DailyQuota"] = "1";
        var network = new FakeHttpHandler(HttpStatusCode.OK, "found");
        var service = ExternalServiceTestHost.Client<IExampleService, ExampleService>(Name, settings, network);
        await service.FindAsync("novi-sad");

        var result = await service.FindAsync("beograd");

        result.Should().Be(ExternalServiceResult<string>.Unavailable(ExternalServiceUnavailableReason.QuotaExhausted));
        network.Calls.Should().Be(1);
    }

    [Fact]
    public async Task Daily_quota_starts_again_when_the_next_UTC_day_begins()
    {
        var settings = ExternalServiceTestHost.Settings(Name);
        settings[$"ExternalServices:{Name}:Limits:DailyQuota"] = "1";
        var network = new FakeHttpHandler(HttpStatusCode.OK, "found");
        var time = new ManualTimeProvider();
        var service = ExternalServiceTestHost.Client<IExampleService, ExampleService>(Name, settings, network, time);
        await service.FindAsync("novi-sad");
        // From 08:00 to midnight UTC and one hour past it: a new day, but not a full 24 hours.
        time.Advance(TimeSpan.FromHours(17));

        var result = await service.FindAsync("beograd");

        result.Outcome.Should().Be(ExternalServiceOutcome.Success);
        network.Calls.Should().Be(2);
    }

    [Fact]
    public async Task Service_whose_every_attempt_in_the_sampling_window_failed_is_not_called_and_is_reported_as_open()
    {
        var settings = ExternalServiceTestHost.Settings(Name);
        settings[$"ExternalServices:{Name}:Retry:Count"] = "0";
        settings[$"ExternalServices:{Name}:CircuitBreaker:Failures"] = "2";
        var network = new FakeHttpHandler(HttpStatusCode.ServiceUnavailable, "");
        var services = ExternalServiceTestHost.Services<IExampleService, ExampleService>(Name, settings, network);
        var service = services.GetRequiredService<IExampleService>();
        await service.FindAsync("novi-sad");
        await service.FindAsync("beograd");

        var result = await service.FindAsync("nis");

        result.Should().Be(ExternalServiceResult<string>.Unavailable(ExternalServiceUnavailableReason.Unavailable));
        network.Calls.Should().Be(2);
        ExternalServiceTestHost.State(services).GetStatus().CircuitBreakerOpen.Should().BeTrue();
    }

    [Fact]
    public async Task Attempt_that_takes_longer_than_its_time_is_given_up_and_repeated_before_the_call_ends_as_unavailable()
    {
        var settings = ExternalServiceTestHost.Settings(Name);
        settings[$"ExternalServices:{Name}:Timeouts:Attempt"] = "00:00:00.100";
        settings[$"ExternalServices:{Name}:Retry:Count"] = "1";
        var network = new HangingHttpHandler();
        var service = ExternalServiceTestHost.Client<IExampleService, ExampleService>(Name, settings, network);

        var result = await service.FindAsync("novi-sad").WaitAsync(TimeSpan.FromSeconds(5));

        result.Should().Be(ExternalServiceResult<string>.Unavailable(ExternalServiceUnavailableReason.Unavailable));
        network.Calls.Should().Be(2);
    }

    [Fact]
    public async Task Call_that_takes_longer_than_its_total_time_ends_as_unavailable_before_every_retry_is_spent()
    {
        var settings = ExternalServiceTestHost.Settings(Name);
        settings[$"ExternalServices:{Name}:Timeouts:Attempt"] = "00:00:00.200";
        settings[$"ExternalServices:{Name}:Timeouts:Total"] = "00:00:00.500";
        settings[$"ExternalServices:{Name}:Retry:Count"] = "5";
        var network = new HangingHttpHandler();
        var service = ExternalServiceTestHost.Client<IExampleService, ExampleService>(Name, settings, network);

        var result = await service.FindAsync("novi-sad").WaitAsync(TimeSpan.FromSeconds(5));

        result.Should().Be(ExternalServiceResult<string>.Unavailable(ExternalServiceUnavailableReason.Unavailable));
        // Six attempts of 200 ms would need 1.2 s; the total time of 500 ms stops the call earlier.
        network.Calls.Should().BeLessThan(6);
    }

    [Fact]
    public async Task Request_that_finds_the_waiting_queue_full_is_refused_as_unavailable_and_sends_nothing()
    {
        var settings = ExternalServiceTestHost.Settings(Name);
        settings[$"ExternalServices:{Name}:Limits:RequestsPerSecond"] = "1";
        settings[$"ExternalServices:{Name}:Limits:QueueLimit"] = "1";
        settings[$"ExternalServices:{Name}:Retry:Count"] = "0";
        var network = new FakeHttpHandler(HttpStatusCode.OK, "found");
        var time = new ManualTimeProvider();
        var service = ExternalServiceTestHost.Client<IExampleService, ExampleService>(Name, settings, network, time);
        await service.FindAsync("novi-sad");
        var waiting = service.FindAsync("beograd");

        var result = await service.FindAsync("nis");

        result.Should().Be(ExternalServiceResult<string>.Unavailable(ExternalServiceUnavailableReason.Unavailable));
        network.Calls.Should().Be(1);
        time.Advance(TimeSpan.FromSeconds(1));
        (await waiting.WaitAsync(TimeSpan.FromSeconds(5))).Outcome.Should().Be(ExternalServiceOutcome.Success);
    }

    [Fact]
    public async Task Answer_whose_body_never_arrives_ends_as_unavailable_once_the_total_time_has_passed()
    {
        var settings = ExternalServiceTestHost.Settings(Name);
        settings[$"ExternalServices:{Name}:Timeouts:Attempt"] = "00:00:00.100";
        settings[$"ExternalServices:{Name}:Timeouts:Total"] = "00:00:00.300";
        var service = ExternalServiceTestHost.Client<IExampleService, ExampleService>(
            Name, settings, new StallingBodyHttpHandler());

        var result = await service.FindAsync("novi-sad").WaitAsync(TimeSpan.FromSeconds(5));

        result.Should().Be(ExternalServiceResult<string>.Unavailable(ExternalServiceUnavailableReason.Unavailable));
    }

    [Fact]
    public async Task Service_is_called_again_once_the_break_is_over_and_a_successful_trial_closes_the_circuit()
    {
        var settings = ExternalServiceTestHost.Settings(Name);
        settings[$"ExternalServices:{Name}:Retry:Count"] = "0";
        settings[$"ExternalServices:{Name}:CircuitBreaker:Failures"] = "2";
        var network = new FakeHttpHandler(
            [HttpStatusCode.ServiceUnavailable, HttpStatusCode.ServiceUnavailable, HttpStatusCode.OK], "found");
        var time = new ManualTimeProvider();
        var services = ExternalServiceTestHost.Services<IExampleService, ExampleService>(Name, settings, network, time);
        var service = services.GetRequiredService<IExampleService>();
        await service.FindAsync("novi-sad");
        time.Advance(TimeSpan.FromSeconds(1));
        await service.FindAsync("beograd");
        time.Advance(TimeSpan.Parse(settings[$"ExternalServices:{Name}:CircuitBreaker:BreakDuration"]!));

        var result = await service.FindAsync("nis").WaitAsync(TimeSpan.FromSeconds(5));

        result.Should().Be(ExternalServiceResult<string>.Success("found"));
        network.Calls.Should().Be(3);
        ExternalServiceTestHost.State(services).GetStatus().CircuitBreakerOpen.Should().BeFalse();
    }

    [Fact]
    public async Task Failed_trial_after_the_break_starts_the_break_again_so_the_next_call_is_refused_at_once()
    {
        var settings = ExternalServiceTestHost.Settings(Name);
        settings[$"ExternalServices:{Name}:Retry:Count"] = "0";
        settings[$"ExternalServices:{Name}:CircuitBreaker:Failures"] = "2";
        var network = new FakeHttpHandler(HttpStatusCode.ServiceUnavailable, "");
        var time = new ManualTimeProvider();
        var service = ExternalServiceTestHost.Client<IExampleService, ExampleService>(Name, settings, network, time);
        await service.FindAsync("novi-sad");
        time.Advance(TimeSpan.FromSeconds(1));
        await service.FindAsync("beograd");
        time.Advance(TimeSpan.Parse(settings[$"ExternalServices:{Name}:CircuitBreaker:BreakDuration"]!));
        await service.FindAsync("nis");

        var result = await service.FindAsync("subotica").WaitAsync(TimeSpan.FromSeconds(5));

        result.Should().Be(ExternalServiceResult<string>.Unavailable(ExternalServiceUnavailableReason.Unavailable));
        network.Calls.Should().Be(3);
    }

    [Fact]
    public async Task Answer_that_redirects_elsewhere_ends_as_unavailable()
    {
        var network = new FakeHttpHandler(HttpStatusCode.Found, "");
        var service = ExternalServiceTestHost.Client<IExampleService, ExampleService>(
            Name, ExternalServiceTestHost.Settings(Name), network);

        var result = await service.FindAsync("novi-sad");

        result.Should().Be(ExternalServiceResult<string>.Unavailable(ExternalServiceUnavailableReason.Unavailable));
        network.Calls.Should().Be(1);
    }

    [Fact]
    public void Real_connection_does_not_follow_a_redirect_so_a_key_never_travels_to_another_address()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(ExternalServiceTestHost.Settings(Name))
            .Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddExternalService<IExampleService, ExampleService>(configuration, Name);
        var factory = services.BuildServiceProvider().GetRequiredService<IHttpMessageHandlerFactory>();

        var handler = factory.CreateHandler(Name);

        while (handler is DelegatingHandler outer)
        {
            handler = outer.InnerHandler!;
        }
        handler.Should().BeOfType<SocketsHttpHandler>().Which.AllowAutoRedirect.Should().BeFalse();
    }

    [Fact]
    public async Task Call_while_the_circuit_is_open_is_refused_at_once_without_waiting_for_a_turn()
    {
        var settings = ExternalServiceTestHost.Settings(Name);
        settings[$"ExternalServices:{Name}:Limits:RequestsPerSecond"] = "1";
        settings[$"ExternalServices:{Name}:Retry:Count"] = "0";
        settings[$"ExternalServices:{Name}:CircuitBreaker:Failures"] = "2";
        var network = new FakeHttpHandler(HttpStatusCode.ServiceUnavailable, "");
        var time = new ManualTimeProvider();
        var service = ExternalServiceTestHost.Client<IExampleService, ExampleService>(Name, settings, network, time);
        await service.FindAsync("novi-sad");
        time.Advance(TimeSpan.FromSeconds(1));
        await service.FindAsync("beograd");

        var result = await service.FindAsync("nis").WaitAsync(TimeSpan.FromSeconds(5));

        result.Should().Be(ExternalServiceResult<string>.Unavailable(ExternalServiceUnavailableReason.Unavailable));
        network.Calls.Should().Be(2);
    }

    [Fact]
    public async Task Calls_after_the_daily_quota_is_spent_are_refused_for_the_quota_at_once_instead_of_filling_the_waiting_queue()
    {
        var settings = ExternalServiceTestHost.Settings(Name);
        settings[$"ExternalServices:{Name}:Limits:RequestsPerSecond"] = "1";
        settings[$"ExternalServices:{Name}:Limits:QueueLimit"] = "1";
        settings[$"ExternalServices:{Name}:Limits:DailyQuota"] = "1";
        settings[$"ExternalServices:{Name}:Retry:Count"] = "0";
        var network = new FakeHttpHandler(HttpStatusCode.OK, "found");
        var time = new ManualTimeProvider();
        var service = ExternalServiceTestHost.Client<IExampleService, ExampleService>(Name, settings, network, time);
        await service.FindAsync("novi-sad");
        var earlier = service.FindAsync("beograd");

        var result = await service.FindAsync("nis").WaitAsync(TimeSpan.FromSeconds(5));

        var quotaSpent = ExternalServiceResult<string>.Unavailable(ExternalServiceUnavailableReason.QuotaExhausted);
        result.Should().Be(quotaSpent);
        (await earlier.WaitAsync(TimeSpan.FromSeconds(5))).Should().Be(quotaSpent);
        network.Calls.Should().Be(1);
    }

    [Fact]
    public async Task Turn_of_a_call_whose_total_time_ran_out_in_the_queue_goes_to_the_next_call()
    {
        var settings = ExternalServiceTestHost.Settings(Name);
        settings[$"ExternalServices:{Name}:Limits:RequestsPerSecond"] = "1";
        settings[$"ExternalServices:{Name}:Timeouts:Attempt"] = "00:00:00.100";
        settings[$"ExternalServices:{Name}:Timeouts:Total"] = "00:00:00.800";
        settings[$"ExternalServices:{Name}:Retry:Count"] = "0";
        var network = new FakeHttpHandler(HttpStatusCode.OK, "found");
        var time = new ManualTimeProvider();
        var service = ExternalServiceTestHost.Client<IExampleService, ExampleService>(Name, settings, network, time);
        await service.FindAsync("novi-sad");
        var abandoned = service.FindAsync("beograd");
        time.Advance(TimeSpan.FromMilliseconds(800));
        await abandoned.WaitAsync(TimeSpan.FromSeconds(5));

        var next = service.FindAsync("nis");

        time.Advance(TimeSpan.FromMilliseconds(200));
        (await next.WaitAsync(TimeSpan.FromSeconds(5))).Outcome.Should().Be(ExternalServiceOutcome.Success);
        network.Calls.Should().Be(2);
    }

    [Fact]
    public async Task Request_refused_as_too_many_is_repeated_only_after_the_wait_the_service_asked_for()
    {
        var settings = ExternalServiceTestHost.Settings(Name);
        settings[$"ExternalServices:{Name}:Retry:Count"] = "1";
        var network = new FakeHttpHandler([HttpStatusCode.TooManyRequests, HttpStatusCode.OK], "found")
        {
            RetryAfter = TimeSpan.FromSeconds(5),
        };
        var time = new ManualTimeProvider();
        var service = ExternalServiceTestHost.Client<IExampleService, ExampleService>(Name, settings, network, time);

        var call = service.FindAsync("novi-sad");

        time.Advance(TimeSpan.FromMilliseconds(4999));
        network.Calls.Should().Be(1);
        time.Advance(TimeSpan.FromMilliseconds(1));
        (await call.WaitAsync(TimeSpan.FromSeconds(5))).Outcome.Should().Be(ExternalServiceOutcome.Success);
        network.Calls.Should().Be(2);
    }

    [Fact]
    public async Task Repeated_attempt_waits_for_its_own_turn_in_the_same_second()
    {
        var settings = ExternalServiceTestHost.Settings(Name);
        settings[$"ExternalServices:{Name}:Limits:RequestsPerSecond"] = "1";
        settings[$"ExternalServices:{Name}:Retry:Count"] = "1";
        var network = new FakeHttpHandler([HttpStatusCode.ServiceUnavailable, HttpStatusCode.OK], "found");
        var time = new ManualTimeProvider();
        var service = ExternalServiceTestHost.Client<IExampleService, ExampleService>(Name, settings, network, time);

        var call = service.FindAsync("novi-sad");

        time.Advance(TimeSpan.FromMilliseconds(999));
        network.Calls.Should().Be(1);
        time.Advance(TimeSpan.FromMilliseconds(1));
        (await call.WaitAsync(TimeSpan.FromSeconds(5))).Outcome.Should().Be(ExternalServiceOutcome.Success);
        network.Calls.Should().Be(2);
    }

    // The message is what the team member reads at startup, so it must name the wrong setting.
    [Theory]
    [InlineData("BaseUrl", "not-an-address", "BaseUrl")]
    [InlineData("UserAgent", "", "UserAgent")]
    [InlineData("Authentication", "Header", "KeyName")]
    [InlineData("Timeouts:Attempt", "00:00:00", "Timeouts:Attempt")]
    [InlineData("Timeouts:Attempt", "00:00:00.005", "Timeouts:Attempt")]
    [InlineData("Timeouts:Total", "00:00:01", "Timeouts:Total")]
    [InlineData("Timeouts:Total", "1.00:00:01", "Timeouts:Total")]
    [InlineData("Limits:RequestsPerSecond", "0", "Limits:RequestsPerSecond")]
    [InlineData("Limits:QueueLimit", "0", "Limits:QueueLimit")]
    [InlineData("Limits:DailyQuota", "0", "Limits:DailyQuota")]
    [InlineData("Retry:Count", "-1", "Retry:Count")]
    [InlineData("Retry:BaseDelay", "-00:00:01", "Retry:BaseDelay")]
    [InlineData("Retry:BaseDelay", "1.00:00:01", "Retry:BaseDelay")]
    [InlineData("CircuitBreaker:Failures", "1", "CircuitBreaker:Failures")]
    [InlineData("CircuitBreaker:SamplingDuration", "00:00:00.100", "CircuitBreaker:SamplingDuration")]
    [InlineData("CircuitBreaker:SamplingDuration", "1.00:00:01", "CircuitBreaker:SamplingDuration")]
    [InlineData("CircuitBreaker:BreakDuration", "00:00:00.100", "CircuitBreaker:BreakDuration")]
    [InlineData("CircuitBreaker:BreakDuration", "1.00:00:01", "CircuitBreaker:BreakDuration")]
    public async Task Server_does_not_start_with_a_setting_outside_its_allowed_values(string setting, string value, string named)
    {
        var settings = ExternalServiceTestHost.Settings(Name);
        settings[$"ExternalServices:{Name}:{setting}"] = value;
        using var host = new HostBuilder()
            .ConfigureServices(services => ExternalServiceTestHost.Register<IExampleService, ExampleService>(
                services, Name, settings, new FakeHttpHandler(HttpStatusCode.OK, "")))
            .Build();

        var starting = () => host.StartAsync();

        await starting.Should().ThrowAsync<OptionsValidationException>().WithMessage($"*{named}*");
    }

    private static Dictionary<string, string?> KeyedSettings(string authentication, string keyName)
    {
        var settings = ExternalServiceTestHost.Settings(Name);
        settings[$"ExternalServices:{Name}:Authentication"] = authentication;
        settings[$"ExternalServices:{Name}:KeyName"] = keyName;
        return settings;
    }
}
