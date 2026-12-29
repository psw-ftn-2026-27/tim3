using Payment.Domain.TourPurchases;
using Shared.Tests;

namespace Exploration.Tests.Integration.Seeds;

internal static class TourPurchaseTokenSeed
{
    public static readonly TourPurchaseToken ArchivedFreeTourForSecondExplorer = new(
        WellKnownUsers.SecondExplorer, ProductSeed.ArchivedHomesteads.TourId,
        new DateTime(2026, 11, 1, 12, 0, 0, DateTimeKind.Utc));

    public static readonly TourPurchaseToken PublishedOldTownForThirdExplorer = new(
        WellKnownUsers.ThirdExplorer, TourSeed.PublishedOldTownWithHiddenMiddleKeyPoint.Id,
        new DateTime(2026, 11, 1, 12, 0, 0, DateTimeKind.Utc));

    public static readonly TourPurchaseToken PublishedOldTownForEighthExplorer = new(
        WellKnownUsers.EighthExplorer, TourSeed.PublishedOldTownWithHiddenMiddleKeyPoint.Id,
        new DateTime(2026, 11, 1, 12, 0, 0, DateTimeKind.Utc));

    public static readonly TourPurchaseToken PublishedVineyardsForFifthExplorer = new(
        WellKnownUsers.FifthExplorer, TourSeed.PublishedVineyards.Id,
        new DateTime(2026, 11, 1, 12, 0, 0, DateTimeKind.Utc));

    public static readonly TourPurchaseToken PublishedLimanForThirdExplorer = new(
        WellKnownUsers.ThirdExplorer, TourSeed.PublishedPaidLiman.Id,
        new DateTime(2026, 11, 20, 12, 0, 0, DateTimeKind.Utc));

    public static readonly TourPurchaseToken MissingTourForSecondExplorer = new(
        WellKnownUsers.SecondExplorer, Guid.Parse("90000000-0000-0000-0000-000000000021"),
        new DateTime(2026, 11, 1, 12, 0, 0, DateTimeKind.Utc));

    public static readonly TourPurchaseToken PublishedLimanBoughtDuringTheTrial = new(
        TrialSeed.TouristWhoBoughtLimanDuringTheTrialId, TourSeed.PublishedPaidLiman.Id, DateTime.UtcNow.AddDays(-1));

    public static readonly TourPurchaseToken PublishedStrandForTheTouristOnTheStrand = new(
        TourExecutionSeed.TouristOnTheStrandId, TourSeed.PublishedFreeStrand.Id,
        new DateTime(2026, 11, 1, 12, 0, 0, DateTimeKind.Utc));

    public static readonly TourPurchaseToken PublishedMonasteriesForTheTouristOnTheMonasteries = new(
        TourExecutionSeed.TouristOnTheMonasteriesId, TourSeed.PublishedMonasteries.Id,
        new DateTime(2026, 11, 1, 12, 0, 0, DateTimeKind.Utc));

    public static readonly TourPurchaseToken PublishedGalleriesForTheTouristWhoBoughtTheGalleries = new(
        TourExecutionSeed.TouristWhoBoughtTheGalleriesId, TourSeed.PublishedPaidFortressGalleries.Id,
        new DateTime(2026, 11, 1, 12, 0, 0, DateTimeKind.Utc));

    public static TourPurchaseToken[] All =>
        [ArchivedFreeTourForSecondExplorer, PublishedOldTownForThirdExplorer, PublishedOldTownForEighthExplorer, PublishedVineyardsForFifthExplorer, PublishedLimanForThirdExplorer, MissingTourForSecondExplorer,
            PublishedLimanBoughtDuringTheTrial, PublishedStrandForTheTouristOnTheStrand,
            PublishedMonasteriesForTheTouristOnTheMonasteries, PublishedGalleriesForTheTouristWhoBoughtTheGalleries];
}
