using Games.Domain.ThematicChallenges;

namespace Games.Application.ThematicChallengeAuthoring;

public sealed record ThematicChallengeDto(
    Guid Id,
    string Name,
    string? Description,
    ThematicChallengeKind Kind,
    PlaceKind PlaceKind,
    string PlaceName,
    int ExperienceGained,
    string? Image,
    ThematicChallengeStatus Status,
    List<ChainChallengeDto> Chain);
