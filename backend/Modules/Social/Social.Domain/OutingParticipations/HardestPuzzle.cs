namespace Social.Domain.OutingParticipations;

// P6: the puzzle of one day with the smallest share of solvers among the members who attempted it.
// SolvedShare is a fraction between 0 and 1, not a percentage.
public sealed record HardestPuzzle(DateOnly Day, double SolvedShare, double WrongAttemptsPerAttempter);
