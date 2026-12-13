using Payment.Domain.Trials;
using Shared.Tests;

namespace Exploration.Tests.Integration.Seeds;

internal static class TrialSeed
{
    public static readonly Trial SixthExplorerActiveTrialOfLiman = new(
        WellKnownUsers.SixthExplorer, TourSeed.PublishedPaidLiman.Id,
        ProductSeed.PaidLimanWithTwoFreeKeyPoints.TrialOffer!.FreeParts, DateTime.UtcNow.AddDays(-1));

    public static readonly Trial NinthExplorerActiveTrialOfLiman = new(
        WellKnownUsers.NinthExplorer, TourSeed.PublishedPaidLiman.Id,
        ProductSeed.PaidLimanWithTwoFreeKeyPoints.TrialOffer!.FreeParts, DateTime.UtcNow.AddDays(-1));

    public static readonly Trial FifthExplorerExpiredTrialOfLiman = new(
        WellKnownUsers.FifthExplorer, TourSeed.PublishedPaidLiman.Id,
        ProductSeed.PaidLimanWithTwoFreeKeyPoints.TrialOffer!.FreeParts, new DateTime(2026, 11, 1, 12, 0, 0, DateTimeKind.Utc));

    public static readonly Trial ThirdExplorerTrialOfLimanBeforePurchase = new(
        WellKnownUsers.ThirdExplorer, TourSeed.PublishedPaidLiman.Id,
        ProductSeed.PaidLimanWithTwoFreeKeyPoints.TrialOffer!.FreeParts, new DateTime(2026, 11, 18, 12, 0, 0, DateTimeKind.Utc));

    public static readonly Trial FourthExplorerExpiredTrialOfLiman = new(
        WellKnownUsers.FourthExplorer, TourSeed.PublishedPaidLiman.Id,
        ProductSeed.PaidLimanWithTwoFreeKeyPoints.TrialOffer!.FreeParts, new DateTime(2026, 11, 1, 12, 0, 0, DateTimeKind.Utc));

    // A tourist who is used only for buying Liman in the middle of a trial, so that no other test
    // sees their purchase or their active execution.
    public static readonly Guid TouristWhoBoughtLimanDuringTheTrialId = Guid.Parse("30000000-0000-0000-0000-000000000001");

    public static readonly Trial TrialOfLimanBeforeTheTouristBoughtIt = new(
        TouristWhoBoughtLimanDuringTheTrialId, TourSeed.PublishedPaidLiman.Id,
        ProductSeed.PaidLimanWithTwoFreeKeyPoints.TrialOffer!.FreeParts, DateTime.UtcNow.AddDays(-2));

    public static Trial[] All =>
        [SixthExplorerActiveTrialOfLiman, NinthExplorerActiveTrialOfLiman, FifthExplorerExpiredTrialOfLiman, ThirdExplorerTrialOfLimanBeforePurchase,
            FourthExplorerExpiredTrialOfLiman, TrialOfLimanBeforeTheTouristBoughtIt];
}
