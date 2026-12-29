using Social.Domain.Clubs;
using Social.Domain.Outings;

namespace Social.Domain.OutingParticipations;

// The statistics of an outing, which need the club's current members, the outing and every
// participation in it.
public static class OutingAnalysis
{
    private const int TopSolversShown = 3;

    public static OutingReport Analyze(Club club, Outing outing, List<OutingParticipation> participations)
    {
        var counted = CountedParticipations(club, outing, participations);
        var participants = counted.Where(IsParticipant).ToList();

        return new OutingReport(
            participants.Select(participation => participation.MemberId).ToList(),
            ParticipationShare(club, outing, participants.Count),
            participants.Count(participation => SolvedCount(participation) == outing.Parcels.Count),
            AverageSolved(participants),
            Hardest(outing, counted),
            TopSolvers(participants));
    }

    // P3: only the current members of the club count, without the organizer of the outing.
    private static List<OutingParticipation> CountedParticipations(Club club, Outing outing,
        List<OutingParticipation> participations)
    {
        return participations
            .Where(participation => participation.OutingId == outing.Id
                && club.IsMember(participation.MemberId)
                && participation.MemberId != outing.OrganizerId)
            .ToList();
    }

    // P3: a participant attempted to answer at least one puzzle; opening a parcel is not enough.
    private static bool IsParticipant(OutingParticipation participation)
    {
        return participation.Progress.Any(progress => progress.HasAttempted);
    }

    // P4: the participants divided by the members counted in P3; without other members than the
    // organizer the share is 0.
    private static double ParticipationShare(Club club, Outing outing, int participantCount)
    {
        var memberCount = club.Members.Count(member => member.UserId != outing.OrganizerId);
        if (memberCount == 0)
        {
            return 0;
        }
        return participantCount / (double)memberCount;
    }

    // P5: the average is per participant, and 0 without participants.
    private static double AverageSolved(List<OutingParticipation> participants)
    {
        if (participants.Count == 0)
        {
            return 0;
        }
        return participants.Sum(SolvedCount) / (double)participants.Count;
    }

    // P6: the smallest share of solvers among the members who attempted the puzzle; on the same share
    // the one with more wrong attempts per member who attempted it, then the one of the earlier day.
    // A puzzle nobody attempted has no share, and without any attempt there is no hardest puzzle.
    private static HardestPuzzle? Hardest(Outing outing, List<OutingParticipation> counted)
    {
        return outing.Parcels
            .Select(parcel => counted
                .SelectMany(participation => participation.Progress)
                .Where(progress => progress.Day == parcel.Day && progress.HasAttempted)
                .ToList())
            .Where(attempts => attempts.Count > 0)
            .Select(attempts => new HardestPuzzle(
                attempts[0].Day,
                attempts.Count(progress => progress.IsSolved) / (double)attempts.Count,
                attempts.Sum(progress => progress.WrongAttempts) / (double)attempts.Count))
            .OrderBy(puzzle => puzzle.SolvedShare)
            .ThenByDescending(puzzle => puzzle.WrongAttemptsPerAttempter)
            .ThenBy(puzzle => puzzle.Day)
            .FirstOrDefault();
    }

    // P7: from the most solved puzzles, then the fewer wrong attempts; members with the same counts
    // come in no particular order, and a member without a solved puzzle is not shown.
    private static List<TopSolver> TopSolvers(List<OutingParticipation> participants)
    {
        return participants
            .Select(participation => new TopSolver(
                participation.MemberId,
                SolvedCount(participation),
                participation.Progress.Sum(progress => progress.WrongAttempts)))
            .Where(solver => solver.Solved > 0)
            .OrderByDescending(solver => solver.Solved)
            .ThenBy(solver => solver.WrongAttempts)
            .Take(TopSolversShown)
            .ToList();
    }

    private static int SolvedCount(OutingParticipation participation)
    {
        return participation.Progress.Count(progress => progress.IsSolved);
    }
}
