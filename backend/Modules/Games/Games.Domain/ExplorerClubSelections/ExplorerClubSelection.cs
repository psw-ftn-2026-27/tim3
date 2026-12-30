using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.ExplorerClubSelections;

// The club an explorer plays for (P2: one selection per explorer). The explorer and the club are referred to by ID
// only. Membership can change outside this module, so the IDs of the explorer's clubs are passed in every time.
public sealed class ExplorerClubSelection : AggregateRoot
{
    private const int LockDays = 30;

    public Guid ExplorerId { get; private set; }
    public Guid ClubId { get; private set; }
    public DateTime SelectedAt { get; private set; }

    // P3
    public DateTime LockedUntil => SelectedAt.AddDays(LockDays);

    private ExplorerClubSelection() { }

    // P1
    public ExplorerClubSelection(Guid explorerId, Guid clubId, IReadOnlyList<Guid> memberClubIds, DateTime now) : base(Guid.NewGuid())
    {
        EnsureMember(clubId, memberClubIds);

        ExplorerId = explorerId;
        ClubId = clubId;
        SelectedAt = now;
    }

    // P1, P3, P4
    public void ChangeClub(Guid clubId, IReadOnlyList<Guid> memberClubIds, DateTime now)
    {
        if (!CanChange(memberClubIds, now))
        {
            throw new DomainException("The club cannot be changed until the 30-day lock ends.");
        }
        EnsureMember(clubId, memberClubIds);
        if (clubId == ClubId)
        {
            throw new DomainException("You already play for this club.");
        }

        ClubId = clubId;
        SelectedAt = now;
    }

    // P4: a deleted club is no longer among the explorer's clubs either.
    public bool IsValid(IReadOnlyList<Guid> memberClubIds) => memberClubIds.Contains(ClubId);

    // P3, P4
    public bool CanChange(IReadOnlyList<Guid> memberClubIds, DateTime now) =>
        now >= LockedUntil || !IsValid(memberClubIds);

    private static void EnsureMember(Guid clubId, IReadOnlyList<Guid> memberClubIds)
    {
        if (!memberClubIds.Contains(clubId))
        {
            throw new DomainException("You can only play for a club you are a member of.");
        }
    }
}
