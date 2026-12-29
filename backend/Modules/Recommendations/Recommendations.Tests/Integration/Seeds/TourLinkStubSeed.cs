using Exploration.Contracts;
using Payment.Contracts;
using Shared.Tests;

namespace Recommendations.Tests.Integration.Seeds;

// Completed tours and purchases standing in for the data of Exploration and Payment. Three users
// complete the fortress, then the vineyards and then the lakes. FifthExplorer goes from the fortress
// straight to the lakes, so four users complete the lakes after the fortress, but only one as the next
// tour. The rows are not in the order of time. The monasteries have two buyers and the lakes one.
// The park has its own users, so that its paths change nothing above. More users go from the park to the
// mill than to the bridge, but fewer of them go on to the tower. As many go from the mill back to the park.
internal static class TourLinkStubSeed
{
    public static readonly Guid FortressId = Guid.Parse("20000000-0000-0000-0000-000000000001");
    public static readonly Guid VineyardsId = Guid.Parse("20000000-0000-0000-0000-000000000002");
    public static readonly Guid LakesId = Guid.Parse("20000000-0000-0000-0000-000000000003");
    public static readonly Guid MonasteriesId = Guid.Parse("20000000-0000-0000-0000-000000000004");

    public static readonly Guid ParkId = Guid.Parse("20000000-0000-0000-0000-000000000005");
    public static readonly Guid MillId = Guid.Parse("20000000-0000-0000-0000-000000000006");
    public static readonly Guid BridgeId = Guid.Parse("20000000-0000-0000-0000-000000000007");
    public static readonly Guid TowerId = Guid.Parse("20000000-0000-0000-0000-000000000008");

    private static readonly DateTime FirstDay = new(2026, 11, 1, 12, 0, 0, DateTimeKind.Utc);

    public static readonly TourCompletion[] Completions =
    [
        new(WellKnownUsers.SecondExplorer, LakesId, FirstDay.AddDays(2)),
        new(WellKnownUsers.SecondExplorer, FortressId, FirstDay),
        new(WellKnownUsers.SecondExplorer, VineyardsId, FirstDay.AddDays(1)),
        new(WellKnownUsers.ThirdExplorer, LakesId, FirstDay.AddDays(40)),
        new(WellKnownUsers.ThirdExplorer, VineyardsId, FirstDay.AddDays(30)),
        new(WellKnownUsers.ThirdExplorer, FortressId, FirstDay),
        new(WellKnownUsers.FourthExplorer, FortressId, FirstDay),
        new(WellKnownUsers.FourthExplorer, LakesId, FirstDay.AddHours(3)),
        new(WellKnownUsers.FourthExplorer, VineyardsId, FirstDay.AddHours(2)),
        new(WellKnownUsers.FifthExplorer, FortressId, FirstDay),
        new(WellKnownUsers.FifthExplorer, LakesId, FirstDay.AddDays(1)),
        .. CompletedInOrder(3, ParkId, MillId, TowerId),
        .. CompletedInOrder(2, ParkId, MillId),
        .. CompletedInOrder(4, ParkId, BridgeId, TowerId),
        .. CompletedInOrder(3, MillId, ParkId)
    ];

    public static readonly TourPurchase[] Purchases =
    [
        new(WellKnownUsers.SecondExplorer, MonasteriesId, FirstDay),
        new(WellKnownUsers.ThirdExplorer, MonasteriesId, FirstDay),
        new(WellKnownUsers.ThirdExplorer, LakesId, FirstDay)
    ];

    // New users who completed the given tours one day after another.
    private static List<TourCompletion> CompletedInOrder(int userCount, params Guid[] tourIds)
    {
        return Enumerable.Range(0, userCount)
            .Select(_ => Guid.NewGuid())
            .SelectMany(userId => tourIds.Select((tourId, day) =>
                new TourCompletion(userId, tourId, FirstDay.AddDays(day))))
            .ToList();
    }
}
