using Games.Application.ThematicChallenges;

namespace Games.Application.CompetitionRacing;

// IsSolved says whether the asking explorer, or a teammate, has solved the challenge in this race.
public sealed record RaceChallengeDto(
    Guid Id,
    ChainChallengeType Type,
    string Name,
    double? Latitude,
    double? Longitude,
    bool IsSolved);
