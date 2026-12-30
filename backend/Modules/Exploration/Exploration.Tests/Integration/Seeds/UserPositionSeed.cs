using Maps.Core.UserPositions;
using Shared.Tests;

namespace Exploration.Tests.Integration.Seeds;

internal static class UserPositionSeed
{
    public static readonly UserPosition ThirdExplorerOnTheMainSquare = new(WellKnownUsers.ThirdExplorer,
        new Coordinates(45.2552, 19.8449), new DateTime(2026, 11, 15, 10, 0, 0, DateTimeKind.Utc));

    public static readonly UserPosition FifthExplorerAtTheFamilyCellar = new(WellKnownUsers.FifthExplorer,
        new Coordinates(45.2032, 19.9328), new DateTime(2026, 11, 15, 10, 30, 0, DateTimeKind.Utc));

    public static readonly UserPosition EighthExplorerAtTheFortress = new(WellKnownUsers.EighthExplorer,
        new Coordinates(45.2517, 19.8620), new DateTime(2026, 11, 15, 11, 0, 0, DateTimeKind.Utc));

    public static readonly UserPosition SixthExplorerInTheDanubePark = new(WellKnownUsers.SixthExplorer,
        new Coordinates(45.2546, 19.8529), new DateTime(2026, 11, 15, 11, 30, 0, DateTimeKind.Utc));

    public static readonly UserPosition NinthExplorerAtTheStoneBridge = new(WellKnownUsers.NinthExplorer,
        new Coordinates(45.2351, 19.8421), new DateTime(2026, 11, 15, 12, 0, 0, DateTimeKind.Utc));

    public static readonly UserPosition TouristWhoBoughtLimanDuringTheTrialAtTheStoneBridge = new(TrialSeed.TouristWhoBoughtLimanDuringTheTrialId,
        new Coordinates(45.2351, 19.8421), new DateTime(2026, 11, 15, 12, 30, 0, DateTimeKind.Utc));

    public static readonly UserPosition EpicSubscriberInTheDanubePark = new(SubscriptionSeed.EpicSubscriberId,
        new Coordinates(45.2546, 19.8529), new DateTime(2026, 11, 15, 13, 0, 0, DateTimeKind.Utc));

    public static UserPosition[] All =>
        [ThirdExplorerOnTheMainSquare, FifthExplorerAtTheFamilyCellar, EighthExplorerAtTheFortress, SixthExplorerInTheDanubePark, NinthExplorerAtTheStoneBridge,
            TouristWhoBoughtLimanDuringTheTrialAtTheStoneBridge, EpicSubscriberInTheDanubePark];
}
