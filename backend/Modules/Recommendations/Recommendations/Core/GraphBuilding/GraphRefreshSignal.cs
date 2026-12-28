namespace Recommendations.Core.GraphBuilding;

// Connects a request to refresh the graph with the background job that rebuilds it. One instance
// for the whole application; the requests live in memory and are lost on a restart, which is
// harmless because the job rebuilds at startup.
public sealed class GraphRefreshSignal
{
    private readonly SemaphoreSlim _requests = new(0);

    public void Request()
    {
        _requests.Release();
    }

    // Returns true as soon as a refresh is requested, or false when the timeout passes without one.
    public Task<bool> WaitAsync(TimeSpan timeout, CancellationToken stoppingToken)
    {
        return _requests.WaitAsync(timeout, stoppingToken);
    }

    // Drops the requests that the coming rebuild already covers.
    public void Clear()
    {
        while (_requests.Wait(0))
        {
        }
    }
}
