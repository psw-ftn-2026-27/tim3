using Maps.Core.UserPositions;
using Shared.Domain.Exceptions;

namespace Maps.Core.Neighbourhoods;

// The rules that need all the neighbourhoods. The caller passes every stored one.
public static class NeighbourhoodPolicy
{
    // The neighbourhood being changed is among the stored ones and is not compared with itself.
    public static void EnsureFitsAmong(Neighbourhood neighbourhood, IEnumerable<Neighbourhood> neighbourhoods)
    {
        var others = neighbourhoods.Where(other => other.Id != neighbourhood.Id).ToList();

        if (others.Any(other => string.Equals(other.Name, neighbourhood.Name, StringComparison.OrdinalIgnoreCase)))
        {
            throw new DomainException($"A neighbourhood named {neighbourhood.Name} already exists.");
        }

        var overlapped = others.FirstOrDefault(other => neighbourhood.Boundary.OverlapsWith(other.Boundary));
        if (overlapped is not null)
        {
            throw new DomainException($"The neighbourhood overlaps with {overlapped.Name}.");
        }
    }

    // A place on a common border belongs to the neighbourhood with the first ID. The ID never changes,
    // so renaming a neighbourhood does not move the place to another one.
    public static Neighbourhood? FindAt(Coordinates place, IEnumerable<Neighbourhood> neighbourhoods)
    {
        return neighbourhoods
            .Where(neighbourhood => neighbourhood.Boundary.Contains(place))
            .MinBy(neighbourhood => neighbourhood.Id);
    }
}
