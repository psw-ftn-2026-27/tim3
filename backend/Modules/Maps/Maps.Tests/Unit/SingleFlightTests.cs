using FluentAssertions;
using Shared.Infrastructure.ExternalServices;
using Xunit;

namespace Maps.Tests.Unit;

public class SingleFlightTests
{
    [Fact]
    public async Task Requests_for_the_same_key_while_a_call_is_running_get_its_result_and_reach_the_service_once()
    {
        var calls = new SingleFlight<string, string>();
        var service = new BlockedService();
        var first = calls.RunOnceAsync("route", service.CallAsync);
        var second = calls.RunOnceAsync("route", service.CallAsync);

        service.Answer("found");

        (await Task.WhenAll(first, second)).Should().Equal("found", "found");
        service.Calls.Should().Be(1);
    }

    [Fact]
    public async Task Requests_for_the_same_key_while_a_call_is_running_all_get_its_failure()
    {
        var calls = new SingleFlight<string, string>();
        var service = new BlockedService();
        var first = calls.RunOnceAsync("route", service.CallAsync);
        var second = calls.RunOnceAsync("route", service.CallAsync);

        service.Fail();

        await FluentActions.Awaiting(() => first).Should().ThrowAsync<HttpRequestException>();
        await FluentActions.Awaiting(() => second).Should().ThrowAsync<HttpRequestException>();
        service.Calls.Should().Be(1);
    }

    [Fact]
    public async Task Request_for_the_same_key_after_the_call_ended_calls_the_service_again()
    {
        var calls = new SingleFlight<string, string>();
        var service = new BlockedService();
        service.Answer("found");
        await calls.RunOnceAsync("route", service.CallAsync);

        await calls.RunOnceAsync("route", service.CallAsync);

        service.Calls.Should().Be(2);
    }

    [Fact]
    public async Task Requests_for_different_keys_each_call_the_service()
    {
        var calls = new SingleFlight<string, string>();
        var service = new BlockedService();
        var first = calls.RunOnceAsync("first route", service.CallAsync);
        var second = calls.RunOnceAsync("second route", service.CallAsync);

        service.Answer("found");

        await Task.WhenAll(first, second);
        service.Calls.Should().Be(2);
    }

    // Odgovara tek kad test kaže, pa drugi zahtev sigurno stiže dok je prvi poziv u toku.
    private sealed class BlockedService
    {
        private readonly TaskCompletionSource<string> _answer = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public int Calls { get; private set; }

        public Task<string> CallAsync()
        {
            Calls++;
            return _answer.Task;
        }

        public void Answer(string value)
        {
            _answer.SetResult(value);
        }

        public void Fail()
        {
            _answer.SetException(new HttpRequestException("The service did not answer."));
        }
    }
}
