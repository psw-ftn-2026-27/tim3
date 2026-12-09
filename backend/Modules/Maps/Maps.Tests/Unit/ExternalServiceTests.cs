using System.Net;
using System.Web;
using FluentAssertions;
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
        settings[$"ExternalServices:{Name}:RequestsPerSecond"] = "1";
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
        settings[$"ExternalServices:{Name}:DailyQuota"] = "1";
        var network = new FakeHttpHandler(HttpStatusCode.OK, "found");
        var service = ExternalServiceTestHost.Client<IExampleService, ExampleService>(Name, settings, network);
        await service.FindAsync("novi-sad");

        var result = await service.FindAsync("beograd");

        result.Should().Be(ExternalServiceResult<string>.Unavailable(ExternalServiceUnavailableReason.QuotaExhausted));
        network.Calls.Should().Be(1);
    }

    private static Dictionary<string, string?> KeyedSettings(string authentication, string keyName)
    {
        var settings = ExternalServiceTestHost.Settings(Name);
        settings[$"ExternalServices:{Name}:Authentication"] = authentication;
        settings[$"ExternalServices:{Name}:KeyName"] = keyName;
        return settings;
    }
}
