using Games.Domain.ThematicChallenges;

namespace Games.Application.ThematicChallengeAuthoring;

// The optional filter of the thematic challenge list, bound from the query string; no kind means all of them.
public sealed record ThematicChallengeFilterDto(ThematicChallengeKind? Kind);
