using Shared.Domain.Exceptions;

namespace Maps.Core.Neighbourhoods;

// The rules that need all the neighbourhoods. The caller passes every stored one; the neighbourhood
// being changed is among them and is not compared with itself.
public static class NeighbourhoodPolicy
{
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
}
