using Payment.Application.Subscriptions;
using Payment.Domain.Subscriptions;

namespace Payment.Application.TourSubscription;

public sealed class TourSubscriptionQueries
{
    private readonly ISubscriptionRepository _subscriptions;
    private readonly ISubscriptionPricesRepository _prices;

    public TourSubscriptionQueries(ISubscriptionRepository subscriptions, ISubscriptionPricesRepository prices)
    {
        _subscriptions = subscriptions;
        _prices = prices;
    }

    // The tier is derived from the periods, so the aggregate answers it; nothing is saved.
    public async Task<SubscriptionDto> GetMySubscriptionAsync(Guid buyerId)
    {
        var now = DateTime.UtcNow;
        var subscription = await _subscriptions.GetByBuyerIdAsync(buyerId);
        var prices = await _prices.GetAsync();
        var tier = subscription?.TierAt(now);
        var renewsAs = tier is null ? null : subscription!.RenewsAs;

        return new SubscriptionDto(
            tier,
            subscription?.ValidUntilAt(now),
            renewsAs,
            renewsAs is null ? null : subscription!.ValidUntilAt(now),
            renewsAs is SubscriptionTier next ? prices.PriceOf(next) : null,
            subscription?.FailedRenewalAt(),
            prices.RareInEc,
            prices.EpicInEc,
            Subscription.RareCartDiscountPercent,
            new SubscriptionTerm(now).EndsAt);
    }
}
