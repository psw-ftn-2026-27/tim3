using Payment.Domain.BundlePurchases;
using Shared.Tests;

namespace Payment.Tests.Integration.Seeds;

internal static class BundlePurchaseSeed
{
    public static readonly BundlePurchase CityAndMuseum = new(
        WellKnownUsers.Explorer, BundleSeed.PublishedCityAndMuseum.Id, 12,
        new DateTime(2026, 11, 21, 10, 0, 0, DateTimeKind.Utc), null);

    public static readonly BundlePurchase CityAndFree = new(
        WellKnownUsers.Explorer, BundleSeed.PublishedCityAndFree.Id, 0,
        new DateTime(2026, 11, 21, 10, 0, 0, DateTimeKind.Utc), null);

    public static readonly BundlePurchase Archived = new(
        WellKnownUsers.Explorer, BundleSeed.Archived.Id, 9,
        new DateTime(2026, 11, 22, 10, 0, 0, DateTimeKind.Utc), null);

    public static readonly BundlePurchase OtherBuyer = new(
        WellKnownUsers.SecondExplorer, BundleSeed.PublishedMuseumAndFree.Id, 7,
        new DateTime(2026, 11, 23, 10, 0, 0, DateTimeKind.Utc), null);

    public static BundlePurchase[] All => [CityAndMuseum, CityAndFree, Archived, OtherBuyer];
}
