using Games.Application.ThematicChallenges;

namespace Games.Application.ThematicChallengeAuthoring;

public sealed record ChainChallengeDto(Guid Id, ChainChallengeType Type, string Name, int ExperienceGained);
