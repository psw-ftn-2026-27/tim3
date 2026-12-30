namespace Payment.Infrastructure.Subscriptions;

// Settings under Payment:SubscriptionSettlement.
internal sealed class SubscriptionSettlementOptions
{
    // The time between two runs of the renewal.
    public TimeSpan Interval { get; set; }
}
