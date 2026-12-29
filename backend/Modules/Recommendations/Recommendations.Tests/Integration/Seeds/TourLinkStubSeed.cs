using Exploration.Contracts;
using Payment.Contracts;
using Shared.Tests;

namespace Recommendations.Tests.Integration.Seeds;

// Completed tours and purchases standing in for the data of Exploration and Payment. Three users
// complete the fortress, then the vineyards and then the lakes. FifthExplorer goes from the fortress
// straight to the lakes, so four users complete the lakes after the fortress, but only one as the next
// tour. The rows are not in the order of time. The monasteries have two buyers and the lakes one.
internal static class TourLinkStubSeed
{
    public static readonly Guid FortressId = Guid.Parse("20000000-0000-0000-0000-000000000001");
    public static readonly Guid VineyardsId = Guid.Parse("20000000-0000-0000-0000-000000000002");
    public static readonly Guid LakesId = Guid.Parse("20000000-0000-0000-0000-000000000003");
    public static readonly Guid MonasteriesId = Guid.Parse("20000000-0000-0000-0000-000000000004");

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
        new(WellKnownUsers.FifthExplorer, LakesId, FirstDay.AddDays(1))
    ];

    public static readonly TourPurchase[] Purchases =
    [
        new(WellKnownUsers.SecondExplorer, MonasteriesId, FirstDay),
        new(WellKnownUsers.ThirdExplorer, MonasteriesId, FirstDay),
        new(WellKnownUsers.ThirdExplorer, LakesId, FirstDay)
    ];
}
