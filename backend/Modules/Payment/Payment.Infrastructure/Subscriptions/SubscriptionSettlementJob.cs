using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Payment.Application.SubscriptionSettlement;

namespace Payment.Infrastructure.Subscriptions;

// Pays out the ended Epic months and renews the subscriptions whose period ended, at startup and then
// once per interval. The job only decides when; the work is SubscriptionSettlementService.SettleAsync,
// run for each subscription in its own scope, so one that fails does not stop the others.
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
        List<Guid> subscriptionIds;
        try
        {
            using var scope = _scopeFactory.CreateScope();
            subscriptionIds = await scope.ServiceProvider.GetRequiredService<SubscriptionSettlementService>()
                .GetSubscriptionsToSettleAsync();
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "The subscriptions to settle could not be read.");
            return;
        }

        foreach (var subscriptionId in subscriptionIds)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                await scope.ServiceProvider.GetRequiredService<SubscriptionSettlementService>().SettleAsync(subscriptionId);
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "The subscription {SubscriptionId} was not settled.", subscriptionId);
            }
        }
    }
}
