namespace Payment.Domain.Subscriptions;

// Active also covers a subscription whose period ended and that waits for the renewal job.
public enum SubscriptionStatus
{
    Active,
    Cancelled,
    Unpaid
}
