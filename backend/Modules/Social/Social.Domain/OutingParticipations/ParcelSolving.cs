using Shared.Domain.Exceptions;
using Social.Domain.Clubs;
using Social.Domain.Outings;

namespace Social.Domain.OutingParticipations;

// The parcel rules that need the club, the outing and the member's participation together. A member
// without a participation gets one here, the first time they act. Like the outing rules, a user who may
// not take part is told the outing does not exist.
public static class ParcelSolving
{
    // P1, P2, P3, P10: a member who is not the organizer opens an unlocked parcel while answers are accepted.
    public static OutingParticipation OpenParcel(Club club, Outing outing, OutingParticipation? participation,
        Guid userId, DateOnly day, DateOnly today)
    {
        EnsureParticipant(club, outing, userId);
        EnsureParcelCanBeSolved(outing, day, today);

        participation ??= new OutingParticipation(outing.Id, userId);
        participation.OpenParcel(day);
        return participation;
    }

    // P1, P2, P3, P10 as for opening; P5 is answered by the puzzle of that day.
    public static OutingParticipation SubmitAnswer(Club club, Outing outing, OutingParticipation? participation,
        Guid userId, DateOnly day, string? answer, DateOnly today)
    {
        EnsureParticipant(club, outing, userId);
        EnsureParcelCanBeSolved(outing, day, today);

        var isCorrect = outing.Parcels.First(parcel => parcel.Day == day).Puzzle.Accepts(answer);
        participation ??= new OutingParticipation(outing.Id, userId);
        participation.RecordAnswer(day, isCorrect);
        return participation;
    }

    // P1, P2: only a member who is not the organizer dismisses the invitation.
    public static OutingParticipation DismissInvitation(Club club, Outing outing, OutingParticipation? participation,
        Guid userId, DateOnly today)
    {
        EnsureParticipant(club, outing, userId);

        participation ??= new OutingParticipation(outing.Id, userId);
        participation.DismissInvitation(today);
        return participation;
    }

    // P4: a member who is not the organizer is invited while the outing accepts answers, unless their
    // participation says today's parcel is opened or the invitation was dismissed today.
    public static bool ShouldInvite(Club club, Outing outing, OutingParticipation? participation, Guid userId, DateOnly today)
    {
        return CanSolve(club, outing, userId, today)
            && (participation is null || participation.ShouldInviteOn(today));
    }

    // P1, P2, P10: whether the user may open parcels and answer at all, asked by the calendar query so
    // that the rule is not repeated there.
    public static bool CanSolve(Club club, Outing outing, Guid userId, DateOnly today)
    {
        return IsParticipant(club, outing, userId) && outing.AcceptsAnswersOn(today);
    }

    private static bool IsParticipant(Club club, Outing outing, Guid userId)
    {
        return club.IsMember(userId) && outing.OrganizerId != userId;
    }

    private static void EnsureParticipant(Club club, Outing outing, Guid userId)
    {
        if (!IsParticipant(club, outing, userId))
        {
            throw new NotFoundException($"Outing {outing.Id} does not exist.");
        }
    }

    // P3: a locked parcel, or a day without a parcel, cannot be opened or answered.
    // P10: nothing is opened or answered on the departure day or for a cancelled outing.
    private static void EnsureParcelCanBeSolved(Outing outing, DateOnly day, DateOnly today)
    {
        if (!outing.IsParcelUnlockedOn(day, today))
        {
            throw new DomainException("This gift is not unlocked yet.");
        }
        if (!outing.AcceptsAnswersOn(today))
        {
            throw new DomainException("The puzzles of this outing no longer accept answers.");
        }
    }
}
