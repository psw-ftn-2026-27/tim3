using Payment.Domain.TourPurchases;
using Shared.Tests;

namespace Payment.Tests.Integration.Seeds;

internal static class TourPurchaseTokenSeed
{
    public static readonly TourPurchaseToken ExplorerMuseumWalk =
        new(WellKnownUsers.Explorer, ProductSeed.MuseumWalk.TourId, new DateTime(2026, 11, 12, 12, 0, 0, DateTimeKind.Utc));

    public static readonly TourPurchaseToken SecondExplorerCityWalk =
        new(WellKnownUsers.SecondExplorer, ProductSeed.CityWalk.TourId, new DateTime(2026, 11, 12, 12, 0, 0, DateTimeKind.Utc));

    // The general coupon would fall on City walk in this buyer's cart, but it was already used for Museum walk.
    public static readonly TourPurchaseToken CouponUserMuseumWalkWithGeneralCoupon =
        new(WellKnownUsers.SixthExplorer, ProductSeed.MuseumWalk.TourId, new DateTime(2026, 11, 12, 12, 0, 0, DateTimeKind.Utc),
            CouponSeed.AuthorGeneralCoupon.Id, 3);

    public static readonly TourPurchaseToken MuseumBeforeAnalyticsPeriod =
        new(WellKnownUsers.SeventhExplorer, ProductSeed.MuseumWalk.TourId, new DateTime(2026, 8, 31, 23, 59, 59, DateTimeKind.Utc));

    public static readonly TourPurchaseToken MuseumAtStartOfAnalyticsPeriod =
        new(WellKnownUsers.FifthExplorer, ProductSeed.MuseumWalk.TourId, new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc));

    public static readonly TourPurchaseToken MuseumAtEndOfAnalyticsPeriod =
        new(WellKnownUsers.SixthExplorer, ProductSeed.MuseumWalk.TourId, new DateTime(2026, 9, 3, 23, 59, 59, DateTimeKind.Utc).AddMicroseconds(999999));

    public static readonly TourPurchaseToken CityInAnalyticsPeriod =
        new(WellKnownUsers.SixthExplorer, ProductSeed.CityWalk.TourId, new DateTime(2026, 9, 3, 12, 0, 0, DateTimeKind.Utc));

    public static readonly TourPurchaseToken CityOneDayAfterAnalyticsPeriod =
        new(WellKnownUsers.FifthExplorer, ProductSeed.CityWalk.TourId, new DateTime(2026, 9, 4, 0, 0, 0, DateTimeKind.Utc));

    public static readonly TourPurchaseToken OtherAuthorsRiverInAnalyticsPeriod =
        new(WellKnownUsers.FifthExplorer, ProductSeed.OtherAuthorRiverWalk.TourId, new DateTime(2026, 9, 2, 12, 0, 0, DateTimeKind.Utc));

    public static TourPurchaseToken[] All =>
        [ExplorerMuseumWalk, SecondExplorerCityWalk, CouponUserMuseumWalkWithGeneralCoupon];

    public static TourPurchaseToken[] ForPartnerSalesAnalytics =>
        [MuseumBeforeAnalyticsPeriod, MuseumAtStartOfAnalyticsPeriod, MuseumAtEndOfAnalyticsPeriod,
            CityInAnalyticsPeriod, CityOneDayAfterAnalyticsPeriod, OtherAuthorsRiverInAnalyticsPeriod];
}
