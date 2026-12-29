using Maps.Core.Neighbourhoods;
using Maps.Core.UserPositions;

namespace Maps.Tests.Integration.Seeds;

internal static class NeighbourhoodSeed
{
    public static readonly Neighbourhood OldTown;
    public static readonly Neighbourhood RiversideSharingASideWithOldTown;

    public static readonly Neighbourhood[] All;

    static NeighbourhoodSeed()
    {
        OldTown = new Neighbourhood("Old Town", new Boundary(
        [
            new Coordinates(45.27, 19.85), new Coordinates(45.25, 19.85),
            new Coordinates(45.25, 19.83), new Coordinates(45.27, 19.83)
        ]));
        RiversideSharingASideWithOldTown = new Neighbourhood("Riverside", new Boundary(
        [
            new Coordinates(45.25, 19.85), new Coordinates(45.27, 19.85), new Coordinates(45.26, 19.87)
        ]));

        All = [OldTown, RiversideSharingASideWithOldTown];
    }
}
