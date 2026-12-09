using Shared.Domain.Exceptions;

namespace Social.Domain.ChronicleEntries;

// Whether an entry is an outing or a competition, and the placement the club won at a competition.
// The two are always checked together, so they form one value: a competition has a placement and
// an outing has none.
public sealed record EntryKindAndPlacement
{
    public EntryKind Kind { get; private init; }
    public Placement? Placement { get; private init; }

    private EntryKindAndPlacement()
    {
    }

    public EntryKindAndPlacement(EntryKind kind, Placement? placement)
    {
        // P1: an entry is an outing or a competition. An enum accepts any number, so values outside it are rejected.
        if (!Enum.IsDefined(kind))
        {
            throw new DomainException("A chronicle entry is either an outing or a competition.");
        }
        if (placement is not null && !Enum.IsDefined(placement.Value))
        {
            throw new DomainException("The placement is first, second or third place, or participation.");
        }
        // P2: a competition is saved only with a placement.
        if (kind == EntryKind.Competition && placement is null)
        {
            throw new DomainException("A competition requires a placement.");
        }
        // P3: an outing is saved only without a placement.
        if (kind == EntryKind.Outing && placement is not null)
        {
            throw new DomainException("An outing cannot have a placement.");
        }

        Kind = kind;
        Placement = placement;
    }
}
