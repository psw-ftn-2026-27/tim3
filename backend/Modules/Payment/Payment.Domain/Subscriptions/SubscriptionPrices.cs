using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Payment.Domain.Subscriptions;

// Both prices together, because the rule that Rare is cheaper than Epic covers the pair.
public sealed class SubscriptionPrices : AggregateRoot
{
    private long _revision;

    public int RareInEc { get; private set; }
    public int EpicInEc { get; private set; }

    private SubscriptionPrices() { }

    public SubscriptionPrices(int rareInEc, int epicInEc) : base(Guid.NewGuid())
    {
        Set(rareInEc, epicInEc);
    }

    public int PriceOf(SubscriptionTier tier) => tier == SubscriptionTier.Rare ? RareInEc : EpicInEc;

    // Prices P4, P5: a new price applies to new subscriptions and renewals; a paid period keeps its own.
    public void Change(int rareInEc, int epicInEc)
    {
        Set(rareInEc, epicInEc);
        _revision++;
    }

    // Prices P2, P3
    private void Set(int rareInEc, int epicInEc)
    {
        if (rareInEc <= 0 || epicInEc <= 0)
        {
            throw new DomainException("A subscription price must be positive.");
        }

        if (rareInEc >= epicInEc)
        {
            throw new DomainException("Rare must cost less than Epic.");
        }

        RareInEc = rareInEc;
        EpicInEc = epicInEc;
    }
}
