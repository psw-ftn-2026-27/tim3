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

    public static readonly TourExecution EighthExplorerActiveOnTheOldTownPastTheMainSquare;
    public static readonly TourExecution SixthExplorerCompletedTheOldTown;
    public static readonly TourExecution NinthExplorerOnTrialPastTheFreeKeyPointsOfLiman;
    public static readonly TourExecution FourthExplorerActiveOnLimanAfterTheTrialExpired;
    public static readonly TourExecution LimanPastTheFreeKeyPointsBoughtDuringTheTrial;

    static TourExecutionSeed()
    {
        var oldTown = TourSeed.PublishedOldTownWithHiddenMiddleKeyPoint;

        EighthExplorerActiveOnTheOldTownPastTheMainSquare = new(WellKnownUsers.EighthExplorer, oldTown.Id, new GeoLocation(45.2551, 19.8451));
        EighthExplorerActiveOnTheOldTownPastTheMainSquare.ReachKeyPoint(oldTown.KeyPoints[0].Id, false);

        SixthExplorerCompletedTheOldTown = new(WellKnownUsers.SixthExplorer, oldTown.Id, new GeoLocation(45.2551, 19.8451));
        SixthExplorerCompletedTheOldTown.ReachKeyPoint(oldTown.KeyPoints[0].Id, false);
        SixthExplorerCompletedTheOldTown.ReachKeyPoint(oldTown.KeyPoints[1].Id, false);
        SixthExplorerCompletedTheOldTown.ReachKeyPoint(oldTown.KeyPoints[2].Id, true);

        var liman = TourSeed.PublishedPaidLiman;
        NinthExplorerOnTrialPastTheFreeKeyPointsOfLiman = new(WellKnownUsers.NinthExplorer, liman.Id, new GeoLocation(45.2440, 19.8560));
        NinthExplorerOnTrialPastTheFreeKeyPointsOfLiman.ReachKeyPoint(liman.KeyPoints[0].Id, false);
        NinthExplorerOnTrialPastTheFreeKeyPointsOfLiman.ReachKeyPoint(liman.KeyPoints[1].Id, false);

        FourthExplorerActiveOnLimanAfterTheTrialExpired = new(WellKnownUsers.FourthExplorer, liman.Id, new GeoLocation(45.2440, 19.8560));
        FourthExplorerActiveOnLimanAfterTheTrialExpired.ReachKeyPoint(liman.KeyPoints[0].Id, false);

        LimanPastTheFreeKeyPointsBoughtDuringTheTrial = new(TrialSeed.TouristWhoBoughtLimanDuringTheTrialId, liman.Id, new GeoLocation(45.2440, 19.8560));
        LimanPastTheFreeKeyPointsBoughtDuringTheTrial.ReachKeyPoint(liman.KeyPoints[0].Id, false);
        LimanPastTheFreeKeyPointsBoughtDuringTheTrial.ReachKeyPoint(liman.KeyPoints[1].Id, false);
    }

    public static TourExecution[] All =>
    [
        ThirdExplorerActiveOnTheOldTown, SeventhExplorerActiveOnTheVineyards,
        EighthExplorerActiveOnTheOldTownPastTheMainSquare, SixthExplorerCompletedTheOldTown,
        NinthExplorerOnTrialPastTheFreeKeyPointsOfLiman, FourthExplorerActiveOnLimanAfterTheTrialExpired,
        LimanPastTheFreeKeyPointsBoughtDuringTheTrial
    ];
}
