namespace Social.Domain.OutingParticipations;

// How the club took part in the parcels of one outing, as OutingAnalysis counts it from the club's
// current members and their participations. Nothing stores the report; it is computed again on every
// request. ParticipationShare is a fraction between 0 and 1, not a percentage. HardestPuzzle is null
// when nobody attempted any puzzle.
public sealed record OutingReport(
    List<Guid> ParticipantIds,
    double ParticipationShare,
    int SolvedAllCount,
    double AverageSolved,
    HardestPuzzle? HardestPuzzle,
    List<TopSolver> TopSolvers)
{
    public int ParticipantCount => ParticipantIds.Count;
}
