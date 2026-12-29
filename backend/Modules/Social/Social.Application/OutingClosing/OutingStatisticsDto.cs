namespace Social.Application.OutingClosing;

// ParticipationShare is a fraction between 0 and 1, not a percentage. HardestPuzzle is null when
// nobody attempted any puzzle.
public sealed record OutingStatisticsDto(
    int ParticipantCount,
    double ParticipationShare,
    int SolvedAllCount,
    double AverageSolved,
    HardestPuzzleDto? HardestPuzzle,
    List<TopSolverDto> TopSolvers);
