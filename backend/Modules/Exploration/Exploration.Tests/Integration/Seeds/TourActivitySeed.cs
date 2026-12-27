using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using Shared.Tests;

namespace Exploration.Tests.Integration.Seeds;

// Not part of ExplorationSeed.All: the test of the daily tour activity seeds only these executions.
internal static class TourActivitySeed
{
    public static readonly DateTime StartedLongAgo = new(2026, 1, 10, 12, 0, 0, DateTimeKind.Utc);

    public static readonly TourExecution StartedLongAgoCompletedToday;
    public static readonly TourExecution StartedAndAbandonedToday;

    static TourActivitySeed()
    {
        var vineyards = TourSeed.PublishedVineyards;

        StartedLongAgoCompletedToday = new(WellKnownUsers.SixthExplorer, vineyards.Id, new GeoLocation(45.2030, 19.9330));
        StartedLongAgoCompletedToday.ReachKeyPoint(vineyards.KeyPoints[0].Id, true);
        // The aggregate always starts now, so an earlier start can only be set past its constructor.
        typeof(TourExecution).GetProperty(nameof(TourExecution.StartedAt))!.SetValue(StartedLongAgoCompletedToday, StartedLongAgo);

        StartedAndAbandonedToday = new(WellKnownUsers.SeventhExplorer, vineyards.Id, new GeoLocation(45.2030, 19.9330));
        StartedAndAbandonedToday.Abandon();
    }

    public static TourExecution[] All => [StartedLongAgoCompletedToday, StartedAndAbandonedToday];
}
