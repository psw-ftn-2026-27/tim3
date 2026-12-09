using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using Shared.Tests;

namespace Exploration.Tests.Integration.Seeds;

internal static class TourExecutionSeed
{
    public static readonly TourExecution ThirdExplorerActiveOnTheOldTown = new(
        WellKnownUsers.ThirdExplorer, TourSeed.PublishedOldTownWithHiddenMiddleKeyPoint.Id, new GeoLocation(45.2549, 19.8440));

    public static readonly TourExecution SeventhExplorerActiveOnTheVineyards = new(
        WellKnownUsers.SeventhExplorer, TourSeed.PublishedVineyards.Id, new GeoLocation(45.2030, 19.9330));

    public static readonly TourExecution FourthExplorerActiveOnTheOldTownPastTheMainSquare;
    public static readonly TourExecution SixthExplorerCompletedTheOldTown;

    static TourExecutionSeed()
    {
        var oldTown = TourSeed.PublishedOldTownWithHiddenMiddleKeyPoint;

        FourthExplorerActiveOnTheOldTownPastTheMainSquare = new(WellKnownUsers.FourthExplorer, oldTown.Id, new GeoLocation(45.2551, 19.8451));
        FourthExplorerActiveOnTheOldTownPastTheMainSquare.ReachKeyPoint(oldTown.KeyPoints[0].Id, false);

        SixthExplorerCompletedTheOldTown = new(WellKnownUsers.SixthExplorer, oldTown.Id, new GeoLocation(45.2551, 19.8451));
        SixthExplorerCompletedTheOldTown.ReachKeyPoint(oldTown.KeyPoints[0].Id, false);
        SixthExplorerCompletedTheOldTown.ReachKeyPoint(oldTown.KeyPoints[1].Id, false);
        SixthExplorerCompletedTheOldTown.ReachKeyPoint(oldTown.KeyPoints[2].Id, true);
    }

    public static TourExecution[] All =>
    [
        ThirdExplorerActiveOnTheOldTown, SeventhExplorerActiveOnTheVineyards,
        FourthExplorerActiveOnTheOldTownPastTheMainSquare, SixthExplorerCompletedTheOldTown
    ];
}
