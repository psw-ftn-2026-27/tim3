namespace Payment.Domain.Subscriptions;

// P4: a period lasts one month from its start; the start is included and the end is not.
public sealed record SubscriptionTerm
{
    public DateTime StartsAt { get; private init; }
    public DateTime EndsAt { get; private init; }

    private SubscriptionTerm() { }

    public SubscriptionTerm(DateTime startsAt)
    {
        StartsAt = startsAt;
        EndsAt = startsAt.AddMonths(1);
    }

    public bool Contains(DateTime moment) => moment >= StartsAt && moment < EndsAt;
}
