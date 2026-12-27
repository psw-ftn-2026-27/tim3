using Games.Application.ThematicChallenges;

namespace Games.Application.CompetitionAuthoring;

public sealed record CompetitionChallengeDto(Guid Id, ChainChallengeType Type, string Name);
