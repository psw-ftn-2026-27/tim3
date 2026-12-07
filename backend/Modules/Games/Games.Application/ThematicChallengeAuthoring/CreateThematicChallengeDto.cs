using Games.Domain.ThematicChallenges;

namespace Games.Application.ThematicChallengeAuthoring;

public sealed record CreateThematicChallengeDto(
    string Name,
    string? Description,
    PlaceKind PlaceKind,
    string PlaceName,
    int ExperienceGained,
    string? Image);
