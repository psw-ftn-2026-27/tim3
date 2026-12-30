using Maps.Core.UserPositions;
using Shared.Tests;

namespace Games.Tests.Integration.Seeds;

internal static class UserPositionSeed
{
    public static readonly UserPosition ExplorerAtTheUndiscoveredGateOfTheFortress;
    public static readonly UserPosition SecondExplorerNearTheStartOfTheOldTown;
    public static readonly UserPosition ThirdExplorerAtTheRailwayStation;
    public static readonly UserPosition FourthExplorerAtTheStartOfTheBudapestBridges;
    public static readonly UserPosition SixthExplorerAtTheBalatonShore;

    private static readonly UserPosition[] Seeded;

    // Playing a quiz trusts a position for 30 seconds only, so this one is made anew on every reseed. It is at the
    // start of the Budapest bridges and next to the Danube quiz, both in the Hungary chain, and at the gathering
    // location of the race through Budapest. FourthExplorer is there too, but with a stale position.
    public static UserPosition NinthExplorerAtTheStartOfTheBudapestBridges() => new(WellKnownUsers.NinthExplorer,
        new Coordinates(47.4979, 19.0402), DateTime.UtcNow);

    public static UserPosition[] All => [.. Seeded, NinthExplorerAtTheStartOfTheBudapestBridges()];

    static UserPositionSeed()
    {
        ExplorerAtTheUndiscoveredGateOfTheFortress = new UserPosition(WellKnownUsers.Explorer,
            new Coordinates(45.25092, 19.8641), new DateTime(2026, 11, 15, 10, 30, 0, DateTimeKind.Utc));

        SecondExplorerNearTheStartOfTheOldTown = new UserPosition(WellKnownUsers.SecondExplorer,
            new Coordinates(45.2552, 19.8451), new DateTime(2026, 11, 15, 11, 0, 0, DateTimeKind.Utc));

        ThirdExplorerAtTheRailwayStation = new UserPosition(WellKnownUsers.ThirdExplorer,
            new Coordinates(45.2671, 19.8335), new DateTime(2026, 11, 15, 11, 30, 0, DateTimeKind.Utc));

        FourthExplorerAtTheStartOfTheBudapestBridges = new UserPosition(WellKnownUsers.FourthExplorer,
            new Coordinates(47.4979, 19.0402), new DateTime(2026, 11, 15, 12, 0, 0, DateTimeKind.Utc));

        SixthExplorerAtTheBalatonShore = new UserPosition(WellKnownUsers.SixthExplorer,
            new Coordinates(46.9070, 17.8900), new DateTime(2026, 11, 22, 10, 0, 0, DateTimeKind.Utc));

        Seeded = [ExplorerAtTheUndiscoveredGateOfTheFortress, SecondExplorerNearTheStartOfTheOldTown, ThirdExplorerAtTheRailwayStation, FourthExplorerAtTheStartOfTheBudapestBridges,
            SixthExplorerAtTheBalatonShore];
    }
}
