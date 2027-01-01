using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Payment.Application.SubscriptionSettlement;

namespace Payment.Infrastructure.Subscriptions;

// Renews the subscriptions whose period ended, at startup and then once per interval. The job only
// decides when; the work is SubscriptionSettlementService.SettleDueAsync.
internal sealed class SubscriptionSettlementJob : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly SubscriptionSettlementOptions _options;
    private readonly ILogger<SubscriptionSettlementJob> _logger;

    public SubscriptionSettlementJob(
        IServiceScopeFactory scopeFactory,
        IOptions<SubscriptionSettlementOptions> options,
        ILogger<SubscriptionSettlementJob> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await SettleAsync();
            await Task.Delay(_options.Interval, stoppingToken);
        }
    }

    // An exception that leaves ExecuteAsync stops the whole application, so a failed run is only
    // logged and the next one tries again.
    private async Task SettleAsync()
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            await scope.ServiceProvider.GetRequiredService<SubscriptionSettlementService>().SettleDueAsync();
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "The due subscriptions were not settled.");
        }
    }
}
