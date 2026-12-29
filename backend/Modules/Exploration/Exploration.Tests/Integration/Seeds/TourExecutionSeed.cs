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
    public static readonly TourExecution ThirdExplorerAbandonedLimanPastTheLimanPark;
    public static readonly TourExecution SecondExplorerAbandonedTheHomesteadsPastTheFirstHomestead;

    // Tourists who are used only for listening to an audio guide, one published and one not, so that
    // no other test sees their purchases or their active executions.
    public static readonly Guid TouristOnTheStrandId = Guid.Parse("30000000-0000-0000-0000-000000000002");
    public static readonly Guid TouristOnTheMonasteriesId = Guid.Parse("30000000-0000-0000-0000-000000000003");
    public static readonly TourExecution TouristActiveOnTheStrandPastTheBridge;
    public static readonly TourExecution TouristActiveOnTheMonasteriesPastKrusedol;
    public static readonly TourExecution TouristCompletedTheStrand;

    // Used only for a suggested path that contains a tour this tourist bought.
    public static readonly Guid TouristWhoBoughtTheGalleriesId = Guid.Parse("30000000-0000-0000-0000-000000000004");
    public static readonly TourExecution TouristWhoBoughtTheGalleriesCompletedTheOldTown;

    // Used only for suggestions: one has no tour left to be offered, the other gets a tour whose paths
    // are not available.
    public static readonly Guid TouristWithoutAnyTourLeftId = Guid.Parse("30000000-0000-0000-0000-000000000005");
    public static readonly Guid TouristWithoutAvailablePathsId = Guid.Parse("30000000-0000-0000-0000-000000000006");
    public static readonly TourExecution TouristWithoutAnyTourLeftCompletedTheStrand;
    public static readonly TourExecution TouristWithoutAvailablePathsCompletedTheStrand;

    static TourExecutionSeed()
    {
        var oldTown = TourSeed.PublishedOldTownWithHiddenMiddleKeyPoint;

        EighthExplorerActiveOnTheOldTownPastTheMainSquare = new(WellKnownUsers.EighthExplorer, oldTown.Id, new GeoLocation(45.2551, 19.8451));
        EighthExplorerActiveOnTheOldTownPastTheMainSquare.ReachKeyPoint(oldTown.KeyPoints[0].Id, false);

        SixthExplorerCompletedTheOldTown = new(WellKnownUsers.SixthExplorer, oldTown.Id, new GeoLocation(45.2551, 19.8451));
        SixthExplorerCompletedTheOldTown.ReachKeyPoint(oldTown.KeyPoints[0].Id, false);
        SixthExplorerCompletedTheOldTown.ReachKeyPoint(oldTown.KeyPoints[1].Id, false);
        SixthExplorerCompletedTheOldTown.ReachKeyPoint(oldTown.KeyPoints[2].Id, true);

        TouristWhoBoughtTheGalleriesCompletedTheOldTown = new(TouristWhoBoughtTheGalleriesId, oldTown.Id, new GeoLocation(45.2551, 19.8451));
        TouristWhoBoughtTheGalleriesCompletedTheOldTown.ReachKeyPoint(oldTown.KeyPoints[0].Id, false);
        TouristWhoBoughtTheGalleriesCompletedTheOldTown.ReachKeyPoint(oldTown.KeyPoints[1].Id, false);
        TouristWhoBoughtTheGalleriesCompletedTheOldTown.ReachKeyPoint(oldTown.KeyPoints[2].Id, true);

        var liman = TourSeed.PublishedPaidLiman;
        NinthExplorerOnTrialPastTheFreeKeyPointsOfLiman = new(WellKnownUsers.NinthExplorer, liman.Id, new GeoLocation(45.2440, 19.8560));
        NinthExplorerOnTrialPastTheFreeKeyPointsOfLiman.ReachKeyPoint(liman.KeyPoints[0].Id, false);
        NinthExplorerOnTrialPastTheFreeKeyPointsOfLiman.ReachKeyPoint(liman.KeyPoints[1].Id, false);

        FourthExplorerActiveOnLimanAfterTheTrialExpired = new(WellKnownUsers.FourthExplorer, liman.Id, new GeoLocation(45.2440, 19.8560));
        FourthExplorerActiveOnLimanAfterTheTrialExpired.ReachKeyPoint(liman.KeyPoints[0].Id, false);

        LimanPastTheFreeKeyPointsBoughtDuringTheTrial = new(TrialSeed.TouristWhoBoughtLimanDuringTheTrialId, liman.Id, new GeoLocation(45.2440, 19.8560));
        LimanPastTheFreeKeyPointsBoughtDuringTheTrial.ReachKeyPoint(liman.KeyPoints[0].Id, false);
        LimanPastTheFreeKeyPointsBoughtDuringTheTrial.ReachKeyPoint(liman.KeyPoints[1].Id, false);

        ThirdExplorerAbandonedLimanPastTheLimanPark = new(WellKnownUsers.ThirdExplorer, liman.Id, new GeoLocation(45.2440, 19.8560));
        ThirdExplorerAbandonedLimanPastTheLimanPark.ReachKeyPoint(liman.KeyPoints[0].Id, false);
        ThirdExplorerAbandonedLimanPastTheLimanPark.ReachKeyPoint(liman.KeyPoints[1].Id, false);
        ThirdExplorerAbandonedLimanPastTheLimanPark.Abandon();

        var homesteads = TourSeed.ArchivedHomesteads;
        SecondExplorerAbandonedTheHomesteadsPastTheFirstHomestead = new(WellKnownUsers.SecondExplorer, homesteads.Id, new GeoLocation(45.3050, 19.8100));
        SecondExplorerAbandonedTheHomesteadsPastTheFirstHomestead.ReachKeyPoint(homesteads.KeyPoints[0].Id, false);
        SecondExplorerAbandonedTheHomesteadsPastTheFirstHomestead.Abandon();

        var strand = TourSeed.PublishedFreeStrand;
        TouristActiveOnTheStrandPastTheBridge = new(TouristOnTheStrandId, strand.Id, new GeoLocation(45.2410, 19.8560));
        TouristActiveOnTheStrandPastTheBridge.ReachKeyPoint(strand.KeyPoints[0].Id, false);
        TouristCompletedTheStrand = new(TouristOnTheStrandId, strand.Id, new GeoLocation(45.2420, 19.8570));
        TouristCompletedTheStrand.ReachKeyPoint(strand.KeyPoints[0].Id, false);
        TouristCompletedTheStrand.ReachKeyPoint(strand.KeyPoints[1].Id, true);

        TouristWithoutAnyTourLeftCompletedTheStrand = new(TouristWithoutAnyTourLeftId, strand.Id, new GeoLocation(45.2420, 19.8570));
        TouristWithoutAnyTourLeftCompletedTheStrand.ReachKeyPoint(strand.KeyPoints[0].Id, false);
        TouristWithoutAnyTourLeftCompletedTheStrand.ReachKeyPoint(strand.KeyPoints[1].Id, true);
        TouristWithoutAvailablePathsCompletedTheStrand = new(TouristWithoutAvailablePathsId, strand.Id, new GeoLocation(45.2420, 19.8570));
        TouristWithoutAvailablePathsCompletedTheStrand.ReachKeyPoint(strand.KeyPoints[0].Id, false);
        TouristWithoutAvailablePathsCompletedTheStrand.ReachKeyPoint(strand.KeyPoints[1].Id, true);

        var monasteries = TourSeed.PublishedMonasteries;
        TouristActiveOnTheMonasteriesPastKrusedol = new(TouristOnTheMonasteriesId, monasteries.Id, new GeoLocation(45.1190, 19.9420));
        TouristActiveOnTheMonasteriesPastKrusedol.ReachKeyPoint(monasteries.KeyPoints[0].Id, false);
    }

    public static TourExecution[] All =>
    [
        ThirdExplorerActiveOnTheOldTown, SeventhExplorerActiveOnTheVineyards,
        EighthExplorerActiveOnTheOldTownPastTheMainSquare, SixthExplorerCompletedTheOldTown,
        NinthExplorerOnTrialPastTheFreeKeyPointsOfLiman, FourthExplorerActiveOnLimanAfterTheTrialExpired,
        LimanPastTheFreeKeyPointsBoughtDuringTheTrial, ThirdExplorerAbandonedLimanPastTheLimanPark,
        SecondExplorerAbandonedTheHomesteadsPastTheFirstHomestead, TouristActiveOnTheStrandPastTheBridge,
        TouristActiveOnTheMonasteriesPastKrusedol, TouristCompletedTheStrand,
        TouristWhoBoughtTheGalleriesCompletedTheOldTown, TouristWithoutAnyTourLeftCompletedTheStrand,
        TouristWithoutAvailablePathsCompletedTheStrand
    ];
}
