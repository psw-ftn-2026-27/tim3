namespace Games.Application.ThematicChallengeSolving;

// The current (published and not expired) thematic challenge of each kind, or null for a kind without one.
public sealed record CurrentThematicChallengesToSolveDto(CurrentThematicChallengeToSolveDto? Weekly,
    CurrentThematicChallengeToSolveDto? Monthly);
