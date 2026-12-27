using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using Shared.Tests;

namespace Exploration.Tests.Integration.Seeds;

// Not part of ExplorationSeed.All: the tests of the run times seed only these executions.
// One tourist abandons the vineyards, completes them later and then completes them again. The same
// tourist also starts the monasteries, which the tests ask about only for someone else.
internal static class TourRunSeed
{
    public static readonly DateTime AbandonedRunStartedAt = new(2026, 1, 10, 12, 0, 0, DateTimeKind.Utc);
    public static readonly DateTime CompletedRunStartedAt = new(2026, 1, 12, 9, 0, 0, DateTimeKind.Utc);
    public static readonly DateTime CompletedRunEndedAt = new(2026, 1, 12, 12, 0, 0, DateTimeKind.Utc);

    public static readonly TourExecution AbandonedVineyards;
    public static readonly TourExecution CompletedVineyards;
    public static readonly TourExecution CompletedVineyardsAgain;
    public static readonly TourExecution ActiveOnTheMonasteries;

    static TourRunSeed()
    {
        var touristId = WellKnownUsers.SixthExplorer;
        var vineyards = TourSeed.PublishedVineyards;
        // The aggregate always starts and ends now, so earlier times can only be set past its methods.
        var startedAt = typeof(TourExecution).GetProperty(nameof(TourExecution.StartedAt))!;
        var endedAt = typeof(TourExecution).GetProperty(nameof(TourExecution.EndedAt))!;

        AbandonedVineyards = new(touristId, vineyards.Id, new GeoLocation(45.2030, 19.9330));
        AbandonedVineyards.Abandon();
        startedAt.SetValue(AbandonedVineyards, AbandonedRunStartedAt);
        endedAt.SetValue(AbandonedVineyards, AbandonedRunStartedAt.AddHours(1));

        CompletedVineyards = new(touristId, vineyards.Id, new GeoLocation(45.2030, 19.9330));
        CompletedVineyards.ReachKeyPoint(vineyards.KeyPoints[0].Id, true);
        startedAt.SetValue(CompletedVineyards, CompletedRunStartedAt);
        endedAt.SetValue(CompletedVineyards, CompletedRunEndedAt);

        CompletedVineyardsAgain = new(touristId, vineyards.Id, new GeoLocation(45.2030, 19.9330));
        CompletedVineyardsAgain.ReachKeyPoint(vineyards.KeyPoints[0].Id, true);
        startedAt.SetValue(CompletedVineyardsAgain, CompletedRunStartedAt.AddDays(5));
        endedAt.SetValue(CompletedVineyardsAgain, CompletedRunEndedAt.AddDays(5));

        ActiveOnTheMonasteries = new(touristId, TourSeed.PublishedMonasteries.Id, new GeoLocation(45.2030, 19.9330));
    }

    public static TourExecution[] All =>
        [CompletedVineyardsAgain, CompletedVineyards, AbandonedVineyards, ActiveOnTheMonasteries];
}
