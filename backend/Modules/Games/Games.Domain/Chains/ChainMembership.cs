using Shared.Domain.Exceptions;

namespace Games.Domain.Chains;

// The chain a quiz, social challenge or location challenge belongs to: that of a thematic challenge or of a
// competition, never both. An ordinary challenge has no membership.
public sealed record ChainMembership
{
    public ChainKind Kind { get; private init; }
    public Guid ChainId { get; private init; }

    // The thematic challenge whose chain this is, or null for the chain of a competition.
    public Guid? ThematicChallengeId => Kind == ChainKind.ThematicChallenge ? ChainId : null;

    private ChainMembership() { }

    public ChainMembership(ChainKind kind, Guid chainId)
    {
        if (!Enum.IsDefined(kind))
        {
            throw new DomainException("A chain belongs either to a thematic challenge or to a competition.");
        }
        if (chainId == Guid.Empty)
        {
            throw new DomainException("A chain membership requires the ID of the chain.");
        }

        Kind = kind;
        ChainId = chainId;
    }
}
