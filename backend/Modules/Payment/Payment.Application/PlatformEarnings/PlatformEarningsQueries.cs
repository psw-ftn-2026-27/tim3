using Payment.Application.Sales;
using Payment.Application.SubscriptionPayouts;
using Payment.Application.Subscriptions;
using Payment.Domain.Earnings;

namespace Payment.Application.PlatformEarnings;

public sealed class PlatformEarningsQueries
{
    private readonly ISaleRepository _sales;
    private readonly ISubscriptionRepository _subscriptions;
    private readonly ISubscriptionPayoutRepository _payouts;
    private readonly EarningsSummary _summary;

    public PlatformEarningsQueries(
        ISaleRepository sales,
        ISubscriptionRepository subscriptions,
        ISubscriptionPayoutRepository payouts,
        EarningsSummary summary)
    {
        _sales = sales;
        _subscriptions = subscriptions;
        _payouts = payouts;
        _summary = summary;
    }

    // The same records as the authors' earnings, all loaded in memory; accepted for this project's size.
    public async Task<PlatformEarningsDto> GetPlatformEarningsAsync()
    {
        var sales = await _sales.GetAllAsync();
        var subscriptions = await _subscriptions.GetAllAsync();
        var payouts = await _payouts.GetAllAsync();
        var earnings = _summary.ForPlatform(
            sales, subscriptions.SelectMany(subscription => subscription.Periods).ToList(), payouts);

        return new PlatformEarningsDto(
            earnings.TotalInEc,
            earnings.PurchaseCommissionInEc,
            earnings.RareSubscriptionsInEc,
            earnings.EpicCommissionInEc,
            earnings.EpicWithoutPayoutInEc);
    }
}
