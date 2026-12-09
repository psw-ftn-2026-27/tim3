namespace Games.Application.ThematicChallengeSolving;

// The current thematic challenge of one kind as the asking explorer sees it: whether they solved it.
public sealed record CurrentThematicChallengeToSolveDto(Guid Id, string Name, string? Image, DateTime Deadline, bool IsSolved);
