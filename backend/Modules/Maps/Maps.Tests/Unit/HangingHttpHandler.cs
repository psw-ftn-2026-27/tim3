namespace Maps.Tests.Unit;

// A service that never answers: every request waits until the caller gives up on it, which in
// the shared support is a timeout cancelling the request.
public sealed class HangingHttpHandler : HttpMessageHandler
{
    private int _calls;

    // How many requests reached the "network".
    public int Calls => _calls;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _calls);
        await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
        throw new InvalidOperationException("A request that never ends cannot get an answer.");
    }
}
