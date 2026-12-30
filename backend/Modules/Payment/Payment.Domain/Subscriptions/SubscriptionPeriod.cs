using Shared.Domain;

namespace Payment.Domain.Subscriptions;

// A paid month of one tier. Rare payments belong to the platform (P9).
public sealed class SubscriptionPeriod : Entity
{
    public SubscriptionTier Tier { get; private set; }
    public SubscriptionTerm Term { get; private set; } = null!;
    public int PaidInEc { get; private set; }
    // Only an Epic period is paid out, once, after it ends.
    public DateTime? PaidOutAt { get; private set; }

    private SubscriptionPeriod() { }

    internal SubscriptionPeriod(SubscriptionTier tier, SubscriptionTerm term, int paidInEc) : base(Guid.NewGuid())
    {
        Tier = tier;
        Term = term;
        PaidInEc = paidInEc;
    }

    internal void MarkPaidOut(DateTime moment)
    {
        PaidOutAt = moment;
    }
}
