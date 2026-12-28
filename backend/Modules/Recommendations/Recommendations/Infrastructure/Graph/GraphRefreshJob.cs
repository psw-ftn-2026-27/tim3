using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Recommendations.Core.GraphBuilding;
using Recommendations.Core.UserGraph;

namespace Recommendations.Infrastructure.Graph;

// Rebuilds the graph at startup, shortly after a requested refresh, and at the latest once per
// interval (P7). Host.Api registers this module last, so every module has migrated by then.
internal sealed class GraphRefreshJob : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IUserGraph _userGraph;
    private readonly GraphRefreshSignal _refreshSignal;
    private readonly GraphRefreshOptions _options;
    private readonly ILogger<GraphRefreshJob> _logger;

    public GraphRefreshJob(
        IServiceScopeFactory scopeFactory,
        IUserGraph userGraph,
        GraphRefreshSignal refreshSignal,
        IOptions<GraphRefreshOptions> options,
        ILogger<GraphRefreshJob> logger)
    {
        _scopeFactory = scopeFactory;
        _userGraph = userGraph;
        _refreshSignal = refreshSignal;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_userGraph.IsConfigured)
        {
            _logger.LogInformation("Neo4j is not configured, so there are no recommendations.");
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            await RebuildAsync();

            var refreshRequested = await _refreshSignal.WaitAsync(_options.Interval, stoppingToken);
            if (refreshRequested)
            {
                await Task.Delay(_options.Delay, stoppingToken);
                _refreshSignal.Clear();
            }
        }
    }

    // An exception that leaves ExecuteAsync stops the whole application, so a failed rebuild is only
    // logged and the next one tries again.
    private async Task RebuildAsync()
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            await scope.ServiceProvider.GetRequiredService<GraphBuildingService>().RebuildAsync();
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "The recommendation graph was not rebuilt.");
        }
    }
}
