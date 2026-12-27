using Games.Application.ThematicChallenges;

namespace Games.Application.CompetitionAuthoring;

// The coordinates say where the challenge is played, for the map of the chain; a location challenge gives its start.
// They are null for a draft quiz or social challenge that has no location yet.
public sealed record CompetitionChallengeDto(
    Guid Id,
    ChainChallengeType Type,
    string Name,
    double? Latitude,
    double? Longitude);
