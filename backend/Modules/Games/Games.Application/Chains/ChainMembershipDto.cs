using Games.Domain.Chains;

namespace Games.Application.Chains;

// The chain a challenge belongs to: the kind says whether ChainId is a thematic challenge or a competition.
public sealed record ChainMembershipDto(ChainKind Kind, Guid ChainId);
