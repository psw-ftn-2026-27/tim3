using Exploration.Contracts;

namespace Administration.Tests.Integration.Seeds;

// The run times that FakeExplorationApi knows, for the purchases of TourPurchaseStubSeed.
public static class TourRunTimesStubSeed
{
    public static readonly TourRunTimes CompletedButBoughtBeforePeriod = new(
        TourPurchaseStubSeed.CompletedButBoughtBeforePeriod.BuyerId,
        TourPurchaseStubSeed.CompletedButBoughtBeforePeriod.TourId,
        new DateTime(2026, 3, 11, 12, 0, 0, DateTimeKind.Utc),
        new DateTime(2026, 3, 11, 12, 0, 0, DateTimeKind.Utc),
        new DateTime(2026, 3, 11, 22, 0, 0, DateTimeKind.Utc));

    // Started a day after the purchase and completed in 3 hours.
    public static readonly TourRunTimes CompletedInPeriod = new(
        TourPurchaseStubSeed.CompletedInPeriod.BuyerId,
        TourPurchaseStubSeed.CompletedInPeriod.TourId,
        new DateTime(2026, 3, 12, 12, 0, 0, DateTimeKind.Utc),
        new DateTime(2026, 3, 12, 12, 0, 0, DateTimeKind.Utc),
        new DateTime(2026, 3, 12, 15, 0, 0, DateTimeKind.Utc));

    // Started 5 days after the purchase.
    public static readonly TourRunTimes StartedAfterPeriod = new(
        TourPurchaseStubSeed.StartedAfterPeriod.BuyerId,
        TourPurchaseStubSeed.StartedAfterPeriod.TourId,
        new DateTime(2026, 3, 25, 12, 0, 0, DateTimeKind.Utc),
        null,
        null);

    public static readonly List<TourRunTimes> All =
    [
        CompletedButBoughtBeforePeriod,
        CompletedInPeriod,
        StartedAfterPeriod
    ];
}
