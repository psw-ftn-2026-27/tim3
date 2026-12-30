using Maps.Core.Neighbourhoods;
using Maps.Core.UserPositions;

namespace Games.Tests.Integration.Seeds;

internal static class NeighbourhoodSeed
{
    public static readonly Neighbourhood OldTown = new("Stari grad", new Boundary(
        [new Coordinates(45.2500, 19.8400), new Coordinates(45.2600, 19.8400),
         new Coordinates(45.2600, 19.8550), new Coordinates(45.2500, 19.8550)]));
    public static readonly Neighbourhood LimanWithoutChallenges = new("Liman", new Boundary(
        [new Coordinates(45.2350, 19.8300), new Coordinates(45.2450, 19.8300),
         new Coordinates(45.2450, 19.8500), new Coordinates(45.2350, 19.8500)]));

    public static Neighbourhood[] All => [OldTown, LimanWithoutChallenges];
}
