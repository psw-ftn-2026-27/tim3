namespace Games.Application.ThematicChallengeAuthoring;

// The current (published and not expired) thematic challenge of each kind, or null for a kind without one.
public sealed record CurrentThematicChallengesDto(CurrentThematicChallengeDto? Weekly, CurrentThematicChallengeDto? Monthly);
