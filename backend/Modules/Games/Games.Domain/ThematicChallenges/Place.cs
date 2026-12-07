using Shared.Domain.Exceptions;

namespace Games.Domain.ThematicChallenges;

public sealed record Place
{
    public PlaceKind Kind { get; private init; }
    public string Name { get; private init; }

    private Place()
    {
        Name = null!;
    }

    public Place(PlaceKind kind, string name)
    {
        if (!Enum.IsDefined(kind))
        {
            throw new DomainException("A place is either a city or a country.");
        }
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("A place requires a name.");
        }

        Kind = kind;
        Name = name;
    }

    // A thematic challenge held in a city is weekly, and one held in a country is monthly.
    public static ThematicChallengeKind ChallengeKindFor(PlaceKind placeKind)
    {
        return placeKind == PlaceKind.City ? ThematicChallengeKind.Weekly : ThematicChallengeKind.Monthly;
    }

    // The same rule read the other way, for finding the thematic challenges of one kind.
    public static PlaceKind PlaceKindFor(ThematicChallengeKind challengeKind)
    {
        return challengeKind == ThematicChallengeKind.Weekly ? PlaceKind.City : PlaceKind.Country;
    }
}
