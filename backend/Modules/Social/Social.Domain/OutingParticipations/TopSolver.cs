namespace Social.Domain.OutingParticipations;

// P7: a member among the three with the most solved puzzles of an outing.
public sealed record TopSolver(Guid MemberId, int Solved, int WrongAttempts);
