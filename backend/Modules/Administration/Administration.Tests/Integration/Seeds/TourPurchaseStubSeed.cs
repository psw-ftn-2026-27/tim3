using Payment.Contracts;
using Shared.Tests;

namespace Administration.Tests.Integration.Seeds;

// The purchases that FakePaymentApi knows. The chosen period is that of DailySalesStubSeed, 11-20
// March 2026. TourRunTimesStubSeed tells what happened to them later.
public static class TourPurchaseStubSeed
{
    public static readonly TourPurchase CompletedButBoughtBeforePeriod = new(
        WellKnownUsers.Explorer, Guid.NewGuid(), new DateTime(2026, 3, 10, 12, 0, 0, DateTimeKind.Utc));
    public static readonly TourPurchase CompletedInPeriod = new(
        WellKnownUsers.Explorer, Guid.NewGuid(), new DateTime(2026, 3, 11, 12, 0, 0, DateTimeKind.Utc));
    public static readonly TourPurchase NeverStarted = new(
        WellKnownUsers.SecondExplorer, Guid.NewGuid(), new DateTime(2026, 3, 15, 12, 0, 0, DateTimeKind.Utc));
    public static readonly TourPurchase StartedAfterPeriod = new(
        WellKnownUsers.ThirdExplorer, Guid.NewGuid(), new DateTime(2026, 3, 20, 12, 0, 0, DateTimeKind.Utc));

    public static readonly List<TourPurchase> All =
    [
        CompletedButBoughtBeforePeriod,
        CompletedInPeriod,
        NeverStarted,
        StartedAfterPeriod
    ];
}
