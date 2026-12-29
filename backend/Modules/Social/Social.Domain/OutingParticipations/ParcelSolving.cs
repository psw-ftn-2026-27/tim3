using Shared.Domain.Exceptions;
using Social.Domain.Outings;

namespace Social.Domain.OutingParticipations;

// The parcel rules that need the club, the outing and the member's participation together, which
// ParcelSolver carries. A member without a participation gets one here, the first time they act. Like
// the outing rules, a user who may not take part is told the outing does not exist.
public static class ParcelSolving
{
    // P1, P2, P3, P10: a member who is not the organizer opens an unlocked parcel while answers are accepted.
    public static OutingParticipation OpenParcel(ParcelSolver solver, DateOnly day, DateOnly today)
    {
        EnsureParticipant(solver);
        EnsureParcelCanBeSolved(solver.Outing, day, today);

        var participation = ParticipationOf(solver);
        participation.OpenParcel(day);
        return participation;
    }

    // P1, P2, P3, P10 as for opening; P5 is answered by the puzzle of that day.
    public static OutingParticipation SubmitAnswer(ParcelSolver solver, DateOnly day, string? answer, DateOnly today)
    {
        EnsureParticipant(solver);
        EnsureParcelCanBeSolved(solver.Outing, day, today);

        var isCorrect = solver.Outing.Parcels.First(parcel => parcel.Day == day).Puzzle.Accepts(answer);
        var participation = ParticipationOf(solver);
        participation.RecordAnswer(day, isCorrect);
        return participation;
    }

    // P1, P2: only a member who is not the organizer dismisses the invitation.
    public static OutingParticipation DismissInvitation(ParcelSolver solver, DateOnly today)
    {
        EnsureParticipant(solver);

        var participation = ParticipationOf(solver);
        participation.DismissInvitation(today);
        return participation;
    }

    // P4: a member who is not the organizer is invited while the outing accepts answers, unless their
    // participation says today's parcel is opened or the invitation was dismissed today.
    public static bool ShouldInvite(ParcelSolver solver, DateOnly today)
    {
        return CanSolve(solver, today)
            && (solver.Participation is null || solver.Participation.ShouldInviteOn(today));
    }

    // P1, P2, P10: whether the user may open parcels and answer at all, asked by the calendar query so
    // that the rule is not repeated there.
    public static bool CanSolve(ParcelSolver solver, DateOnly today)
    {
        return IsParticipant(solver) && solver.Outing.AcceptsAnswersOn(today);
    }

    private static bool IsParticipant(ParcelSolver solver)
    {
        return solver.Club.IsMember(solver.UserId) && solver.Outing.OrganizerId != solver.UserId;
    }

    private static void EnsureParticipant(ParcelSolver solver)
    {
        if (!IsParticipant(solver))
        {
            throw new NotFoundException($"Outing {solver.Outing.Id} does not exist.");
        }
    }

    private static OutingParticipation ParticipationOf(ParcelSolver solver)
    {
        return solver.Participation ?? new OutingParticipation(solver.Outing.Id, solver.UserId);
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
