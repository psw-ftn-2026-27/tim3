using Payment.Domain.Trials;
using Shared.Tests;

namespace Payment.Tests.Integration.Seeds;

internal static class TrialSeed
{
    // The buyer has River walk in the cart and enough EC to buy it while the trial is active.
    public static readonly Guid BuyerTryingRiverWalkId = Guid.Parse("20000000-0000-0000-0000-000000000004");

    public static readonly Trial ExplorerExpiredTrialOfRiverWalk = new(
        WellKnownUsers.Explorer, ProductSeed.OtherAuthorRiverWalk.TourId, 1, new DateTime(2026, 11, 1, 12, 0, 0, DateTimeKind.Utc));

    public static readonly Trial BuyerActiveTrialOfRiverWalk = new(
        BuyerTryingRiverWalkId, ProductSeed.OtherAuthorRiverWalk.TourId, 1, DateTime.UtcNow.AddDays(-1));

    // City walk no longer offers a trial, but it was tried before the offer was withdrawn.
    public static readonly Trial ExplorerExpiredTrialOfCityWalkWithoutOffer = new(
        WellKnownUsers.Explorer, ProductSeed.CityWalk.TourId, 1, new DateTime(2026, 11, 1, 12, 0, 0, DateTimeKind.Utc));

    // A buyer who started a trial of City walk shortly before its author withdrew the offer.
    public static readonly Guid BuyerTryingCityWalkId = Guid.Parse("30000000-0000-0000-0000-000000000001");

    public static readonly Trial BuyerActiveTrialOfCityWalkWithoutOffer = new(
        BuyerTryingCityWalkId, ProductSeed.CityWalk.TourId, 2, DateTime.UtcNow.AddDays(-1));

    public static Trial[] All =>
        [ExplorerExpiredTrialOfRiverWalk, BuyerActiveTrialOfRiverWalk, ExplorerExpiredTrialOfCityWalkWithoutOffer, BuyerActiveTrialOfCityWalkWithoutOffer];
}
