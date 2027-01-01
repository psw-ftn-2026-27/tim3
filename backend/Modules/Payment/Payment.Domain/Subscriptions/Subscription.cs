using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Payment.Domain.Subscriptions;

// One per buyer (P2). The tier is computed when it is read and never stored.
public sealed class Subscription : AggregateRoot
{
    public const int RareCartDiscountPercent = 30;

    private readonly List<SubscriptionPeriod> _periods = [];
    private long _revision;

    public Guid BuyerId { get; private set; }
    public SubscriptionStatus Status { get; private set; }
    // The tier of the next period; null when the subscription will not renew.
    public SubscriptionTier? RenewsAs { get; private set; }
    public IReadOnlyCollection<SubscriptionPeriod> Periods => _periods.AsReadOnly();

    private Subscription() { }

    public Subscription(Guid buyerId) : base(Guid.NewGuid())
    {
        if (buyerId == Guid.Empty)
        {
            throw new DomainException("A subscription must have a buyer.");
        }

        BuyerId = buyerId;
        // Without a period the subscription gives nothing, like one that ended after a cancellation.
        Status = SubscriptionStatus.Cancelled;
    }

    private SubscriptionPeriod? LastPeriod => _periods.MaxBy(period => period.Term.StartsAt);

    // Renewal P11: a period that ended still counts while the subscription waits for the renewal job,
    // unless it was cancelled, which ends it exactly at the end of the period.
    public SubscriptionTier? TierAt(DateTime moment) => PeriodGivingTierAt(moment)?.Tier;

    public DateTime? ValidUntilAt(DateTime moment) => PeriodGivingTierAt(moment)?.Term.EndsAt;

    // P10, P11
    public bool OpensAllToursAt(DateTime moment) => TierAt(moment) == SubscriptionTier.Epic;

    // P6
    public int CartDiscountPercentAt(DateTime moment) =>
        TierAt(moment) == SubscriptionTier.Rare ? RareCartDiscountPercent : 0;

    public bool IsDueAt(DateTime moment) =>
        Status == SubscriptionStatus.Active && LastPeriod is { } last && last.Term.EndsAt <= moment;

    // The end of the period whose renewal failed, while the buyer has not subscribed again.
    public DateTime? FailedRenewalAt() => Status == SubscriptionStatus.Unpaid ? LastPeriod?.Term.EndsAt : null;

    // Payout P1: every ended Epic period waits for its payout, whatever happened to the subscription since.
    public IReadOnlyList<SubscriptionPeriod> EndedEpicPeriodsToPayOutAt(DateTime moment) =>
        _periods
            .Where(period => period.Tier == SubscriptionTier.Epic && period.Term.EndsAt <= moment && period.PaidOutAt is null)
            .OrderBy(period => period.Term.StartsAt)
            .ToList();

    // Payout P8: a period is paid out exactly once, and only after it ended.
    internal SubscriptionPeriod MarkPaidOut(Guid periodId, DateTime moment)
    {
        var period = EndedEpicPeriodsToPayOutAt(moment).SingleOrDefault(period => period.Id == periodId)
            ?? throw new DomainException("Only an ended Epic period that was not paid out can be paid out.");

        period.MarkPaidOut(moment);
        _revision++;
        return period;
    }

    // P2, P4
    internal void StartPeriod(SubscriptionTier tier, int priceInEc, DateTime moment)
    {
        if (TierAt(moment) is not null)
        {
            throw new DomainException("You already have a subscription.");
        }

        _periods.Add(new SubscriptionPeriod(tier, new SubscriptionTerm(moment), priceInEc));
        Status = SubscriptionStatus.Active;
        RenewsAs = tier;
        _revision++;
    }

    // Renewal P4: the tier stays until the end of the period, and the paid month is not refunded.
    public void Cancel(DateTime moment)
    {
        if (CurrentPeriodAt(moment) is null || RenewsAs is null)
        {
            throw new DomainException("You have no subscription that renews.");
        }

        RenewsAs = null;
        _revision++;
    }

    // Renewal P5
    public void Resume(DateTime moment)
    {
        var current = CurrentPeriodAt(moment);
        if (current is null || RenewsAs is not null)
        {
            throw new DomainException("You have no cancelled subscription that is still valid.");
        }

        RenewsAs = current.Tier;
        _revision++;
    }

    // Renewal P7, P8: choosing the current tier withdraws a change.
    public void ChooseNextTier(SubscriptionTier tier, DateTime moment)
    {
        if (CurrentPeriodAt(moment) is null || RenewsAs is null)
        {
            throw new DomainException("Only a subscription that renews can change its tier.");
        }

        RenewsAs = tier;
        _revision++;
    }

    // Renewal P2, P9: the next period starts where the last one ended, also when the job runs late.
    internal void Renew(int priceInEc, DateTime moment)
    {
        if (!IsDueAt(moment) || RenewsAs is not SubscriptionTier tier)
        {
            throw new DomainException("The subscription is not due for renewal.");
        }

        _periods.Add(new SubscriptionPeriod(tier, new SubscriptionTerm(LastPeriod!.Term.EndsAt), priceInEc));
        _revision++;
    }

    // Renewal P3
    internal void MarkUnpaid()
    {
        Status = SubscriptionStatus.Unpaid;
        RenewsAs = null;
        _revision++;
    }

    // Renewal P6
    internal void EndAfterCancellation()
    {
        Status = SubscriptionStatus.Cancelled;
        _revision++;
    }

    private SubscriptionPeriod? CurrentPeriodAt(DateTime moment) =>
        _periods.SingleOrDefault(period => period.Term.Contains(moment));

    private SubscriptionPeriod? PeriodGivingTierAt(DateTime moment)
    {
        var current = CurrentPeriodAt(moment);
        if (current is not null)
        {
            return current;
        }

        var last = LastPeriod;
        var waitsForRenewal = Status == SubscriptionStatus.Active && RenewsAs is not null;
        return last is not null && last.Term.EndsAt <= moment && waitsForRenewal ? last : null;
    }
}
