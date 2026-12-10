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

    public static Trial[] All =>
        [SixthExplorerActiveTrialOfLiman, NinthExplorerActiveTrialOfLiman, FifthExplorerExpiredTrialOfLiman, ThirdExplorerTrialOfLimanBeforePurchase,
            FourthExplorerExpiredTrialOfLiman];
}
