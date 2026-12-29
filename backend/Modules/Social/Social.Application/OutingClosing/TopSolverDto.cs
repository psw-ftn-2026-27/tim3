namespace Social.Application.OutingClosing;

public sealed record TopSolverDto(Guid UserId, string DisplayName, int Solved, int WrongAttempts);
