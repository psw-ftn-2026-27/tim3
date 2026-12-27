using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using Shared.Tests;

namespace Exploration.Tests.Integration.Seeds;

// Not part of ExplorationSeed.All: the test of the runs of a period seeds only these executions, all of
// the vineyards. The period is 11-20 March 2026. Three users started the tour in it, and two of them
// completed a run they started in it. The third one abandoned it and completed the tour only in a new run,
// started after the period.
internal static class TourPeriodRunSeed
{
    public static readonly DateTime FirstDay = new(2026, 3, 11, 0, 0, 0, DateTimeKind.Utc);
    public static readonly DateTime LastDay = new(2026, 3, 20, 0, 0, 0, DateTimeKind.Utc);

    public static readonly TourExecution SixthExplorerStartedBeforeAndCompletedInPeriod;
    public static readonly TourExecution SeventhExplorerCompletedOnFirstDay;
    public static readonly TourExecution SeventhExplorerCompletedAgain;
    public static readonly TourExecution EighthExplorerStartedOnLastDayAndCompletedAfterPeriod;
    public static readonly TourExecution NinthExplorerStartedBeforeAndCompletedInPeriod;
    public static readonly TourExecution NinthExplorerAbandonedInPeriod;
    public static readonly TourExecution NinthExplorerStartedAgainAndCompletedAfterPeriod;

    static TourPeriodRunSeed()
    {
        var tourId = TourSeed.PublishedVineyards.Id;
        var keyPointId = TourSeed.PublishedVineyards.KeyPoints[0].Id;
        // The aggregate always starts and ends now, so earlier times can only be set past its methods.
        var startedAt = typeof(TourExecution).GetProperty(nameof(TourExecution.StartedAt))!;
        var endedAt = typeof(TourExecution).GetProperty(nameof(TourExecution.EndedAt))!;

        SixthExplorerStartedBeforeAndCompletedInPeriod = new(WellKnownUsers.SixthExplorer, tourId, new GeoLocation(45.2030, 19.9330));
        SixthExplorerStartedBeforeAndCompletedInPeriod.ReachKeyPoint(keyPointId, true);
        startedAt.SetValue(SixthExplorerStartedBeforeAndCompletedInPeriod, FirstDay.AddHours(-1));
        endedAt.SetValue(SixthExplorerStartedBeforeAndCompletedInPeriod, FirstDay.AddHours(1));

        SeventhExplorerCompletedOnFirstDay = new(WellKnownUsers.SeventhExplorer, tourId, new GeoLocation(45.2030, 19.9330));
        SeventhExplorerCompletedOnFirstDay.ReachKeyPoint(keyPointId, true);
        startedAt.SetValue(SeventhExplorerCompletedOnFirstDay, FirstDay);
        endedAt.SetValue(SeventhExplorerCompletedOnFirstDay, FirstDay.AddHours(2));

        SeventhExplorerCompletedAgain = new(WellKnownUsers.SeventhExplorer, tourId, new GeoLocation(45.2030, 19.9330));
        SeventhExplorerCompletedAgain.ReachKeyPoint(keyPointId, true);
        startedAt.SetValue(SeventhExplorerCompletedAgain, FirstDay.AddDays(3));
        endedAt.SetValue(SeventhExplorerCompletedAgain, FirstDay.AddDays(3).AddHours(2));

        EighthExplorerStartedOnLastDayAndCompletedAfterPeriod = new(WellKnownUsers.EighthExplorer, tourId, new GeoLocation(45.2030, 19.9330));
        EighthExplorerStartedOnLastDayAndCompletedAfterPeriod.ReachKeyPoint(keyPointId, true);
        startedAt.SetValue(EighthExplorerStartedOnLastDayAndCompletedAfterPeriod, LastDay.AddHours(23));
        endedAt.SetValue(EighthExplorerStartedOnLastDayAndCompletedAfterPeriod, LastDay.AddHours(25));

        NinthExplorerStartedBeforeAndCompletedInPeriod = new(WellKnownUsers.NinthExplorer, tourId, new GeoLocation(45.2030, 19.9330));
        NinthExplorerStartedBeforeAndCompletedInPeriod.ReachKeyPoint(keyPointId, true);
        startedAt.SetValue(NinthExplorerStartedBeforeAndCompletedInPeriod, FirstDay.AddHours(-1));
        endedAt.SetValue(NinthExplorerStartedBeforeAndCompletedInPeriod, FirstDay.AddHours(1));

        NinthExplorerAbandonedInPeriod = new(WellKnownUsers.NinthExplorer, tourId, new GeoLocation(45.2030, 19.9330));
        NinthExplorerAbandonedInPeriod.Abandon();
        startedAt.SetValue(NinthExplorerAbandonedInPeriod, FirstDay.AddDays(1));
        endedAt.SetValue(NinthExplorerAbandonedInPeriod, FirstDay.AddDays(1).AddHours(1));

        NinthExplorerStartedAgainAndCompletedAfterPeriod = new(WellKnownUsers.NinthExplorer, tourId, new GeoLocation(45.2030, 19.9330));
        NinthExplorerStartedAgainAndCompletedAfterPeriod.ReachKeyPoint(keyPointId, true);
        startedAt.SetValue(NinthExplorerStartedAgainAndCompletedAfterPeriod, LastDay.AddDays(2));
        endedAt.SetValue(NinthExplorerStartedAgainAndCompletedAfterPeriod, LastDay.AddDays(2).AddHours(2));
    }

    public static TourExecution[] All =>
    [
        SixthExplorerStartedBeforeAndCompletedInPeriod, SeventhExplorerCompletedOnFirstDay, SeventhExplorerCompletedAgain,
        EighthExplorerStartedOnLastDayAndCompletedAfterPeriod, NinthExplorerStartedBeforeAndCompletedInPeriod,
        NinthExplorerAbandonedInPeriod, NinthExplorerStartedAgainAndCompletedAfterPeriod
    ];
}
