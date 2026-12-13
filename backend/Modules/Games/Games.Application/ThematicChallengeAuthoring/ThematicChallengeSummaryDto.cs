using Games.Domain.ThematicChallenges;

namespace Games.Application.ThematicChallengeAuthoring;

public sealed record ThematicChallengeSummaryDto(
    Guid Id,
    string Name,
    ThematicChallengeKind Kind,
    PlaceKind PlaceKind,
    string PlaceName,
    ThematicChallengeStatus Status,
    DateTime? PublishedAt,
    DateTime? Deadline,
    bool Expired);
