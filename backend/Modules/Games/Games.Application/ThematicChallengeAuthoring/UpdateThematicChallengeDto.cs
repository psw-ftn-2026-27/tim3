using Games.Domain.ThematicChallenges;

namespace Games.Application.ThematicChallengeAuthoring;

public sealed record UpdateThematicChallengeDto(
    string Name,
    string? Description,
    PlaceKind PlaceKind,
    string PlaceName,
    int ExperienceGained,
    string? Image);
