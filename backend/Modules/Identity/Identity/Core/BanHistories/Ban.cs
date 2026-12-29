using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Identity.Core.BanHistories;

// One recorded decision. Nothing in it changes later, except that a lift is added once.
public sealed class Ban : Entity
{
    public BanDuration Duration { get; private set; }
    public string Reason { get; private set; } = "";
    public Guid BannedBy { get; private set; }
    public DateTime BannedAt { get; private set; }
    // Empty for a permanent ban.
    public DateTime? BannedUntil { get; private set; }
    public Guid? LiftedBy { get; private set; }
    public DateTime? LiftedAt { get; private set; }

    private Ban() { }

    internal Ban(BanDuration duration, string reason, Guid bannedBy, DateTime bannedAt) : base(Guid.NewGuid())
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("A ban must have a reason.");
        }

        Duration = duration;
        Reason = reason;
        BannedBy = bannedBy;
        BannedAt = bannedAt;
        BannedUntil = EndOf(duration, bannedAt);
    }

    internal bool IsActiveAt(DateTime moment)
    {
        return LiftedAt is null && (BannedUntil is null || moment < BannedUntil);
    }

    internal void Lift(Guid liftedBy, DateTime moment)
    {
        LiftedBy = liftedBy;
        LiftedAt = moment;
    }

    private static DateTime? EndOf(BanDuration duration, DateTime bannedAt)
    {
        return duration switch
        {
            BanDuration.SevenDays => bannedAt.AddDays(7),
            BanDuration.ThirtyDays => bannedAt.AddDays(30),
            BanDuration.Permanent => null,
            _ => throw new DomainException("A ban lasts 7 days, 30 days or permanently.")
        };
    }
}
