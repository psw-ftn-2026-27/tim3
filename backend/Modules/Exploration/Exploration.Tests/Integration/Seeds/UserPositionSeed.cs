using Maps.Core.UserPositions;
using Shared.Tests;

namespace Exploration.Tests.Integration.Seeds;

internal static class UserPositionSeed
{
    public static readonly UserPosition ThirdExplorerOnTheMainSquare = new(WellKnownUsers.ThirdExplorer,
        new Coordinates(45.2552, 19.8449), new DateTime(2026, 11, 15, 10, 0, 0, DateTimeKind.Utc));

    public static readonly UserPosition FifthExplorerAtTheFamilyCellar = new(WellKnownUsers.FifthExplorer,
        new Coordinates(45.2032, 19.9328), new DateTime(2026, 11, 15, 10, 30, 0, DateTimeKind.Utc));

    public static UserPosition[] All => [ThirdExplorerOnTheMainSquare, FifthExplorerAtTheFamilyCellar];
}
