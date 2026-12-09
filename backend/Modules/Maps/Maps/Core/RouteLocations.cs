using Maps.Core.UserPositions;
using Maps.Core.WalkingRoutes;
using Shared.Domain.Exceptions;

namespace Maps.Core;

public sealed record RouteLocations
{
    public const int MinCount = 2;

    public IReadOnlyList<Coordinates> Locations { get; }

    public RouteLocations(IReadOnlyList<LocationDto> locations)
    {
        if (locations.Count < MinCount)
        {
            throw new DomainException("A route needs at least two locations.");
        }
        // Svaka lokacija postaje Coordinates, koji čuva pravilo opsega, pa lokacija van opsega
        // odbija putanju pre poziva servisa. Nova lista, da kasnija izmena liste pozivaoca ne
        // promeni putanju.
        Locations = locations
            .Select(location => new Coordinates(location.Latitude, location.Longitude))
            .ToList()
            .AsReadOnly();
    }

    // Record listu poredi po referenci. Dve putanje su iste kada imaju iste lokacije istim
    // redom, poređene tačno onako kako su poslate; zato je putanja ključ keša.
    public bool Equals(RouteLocations? other)
    {
        return other is not null && Locations.SequenceEqual(other.Locations);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var location in Locations)
        {
            hash.Add(location);
        }

        return hash.ToHashCode();
    }
}
