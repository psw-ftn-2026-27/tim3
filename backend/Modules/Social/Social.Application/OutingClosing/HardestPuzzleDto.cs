namespace Social.Application.OutingClosing;

// SolvedShare is a fraction between 0 and 1, not a percentage.
public sealed record HardestPuzzleDto(DateOnly Day, string Text, double SolvedShare, double WrongAttemptsPerAttempter);
