using Games.Application.Quizzes;
using Games.Application.ThematicChallenges;
using Games.Domain.ThematicChallengeParticipations;

namespace Games.Application.ThematicChallengeSolving;

// ExperienceGained is the XP a solved challenge brought the explorer, or the XP an unsolved one can bring.
// Description is shown on hover and only a quiz has one; Location is where the challenge starts, for the map.
public sealed record ChainChallengeToSolveDto(Guid Id, ChainChallengeType Type, string Name, int ExperienceGained,
    ChainChallengeState State, string? Description, LocationDto? Location);
