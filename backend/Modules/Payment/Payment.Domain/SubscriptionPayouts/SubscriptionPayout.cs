using Payment.Domain.Subscriptions;
using Shared.Domain;

namespace Payment.Domain.SubscriptionPayouts;

// How one ended Epic period was shared out. It exists also when no tour took part, so the whole
// payment is recorded as the platform's (P6). It never changes after it is made.
public sealed class SubscriptionPayout : AggregateRoot
{
    private readonly List<PayoutShare> _shares = [];

    public Guid SubscriptionId { get; private set; }
    public Guid BuyerId { get; private set; }
    // The period's bounds as plain values, so the database can keep one payout per period (P8).
    public DateTime PeriodStartsAt { get; private set; }
    public DateTime PeriodEndsAt { get; private set; }
    public int PaidInEc { get; private set; }
    public int PlatformShareInEc { get; private set; }
    public DateTime PaidOutAt { get; private set; }
    public IReadOnlyCollection<PayoutShare> Shares => _shares.AsReadOnly();

    private SubscriptionPayout() { }

    // P7: the platform gets what the shares leave, so together they are the payment.
    internal SubscriptionPayout(
        Guid subscriptionId, Guid buyerId, SubscriptionTerm term, int paidInEc, List<PayoutShare> shares, DateTime paidOutAt)
        : base(Guid.NewGuid())
    {
        SubscriptionId = subscriptionId;
        BuyerId = buyerId;
        PeriodStartsAt = term.StartsAt;
        PeriodEndsAt = term.EndsAt;
        PaidInEc = paidInEc;
        _shares.AddRange(shares);
        PlatformShareInEc = paidInEc - shares.Sum(share => share.AmountInEc);
        PaidOutAt = paidOutAt;
    }
}
