using Payment.Contracts;

namespace Administration.Tests.Integration.Seeds;

// The sales that FakePaymentApi knows. The chosen period in the tests is 11-20 March 2026, so the
// previous one is 1-10 March 2026.
public static class DailySalesStubSeed
{
    public static readonly DailySales DayBeforePreviousPeriod = new(new DateOnly(2026, 2, 28), 1000, 100);
    public static readonly DailySales FirstDayOfPreviousPeriod = new(new DateOnly(2026, 3, 1), 30, 3);
    public static readonly DailySales LastDayOfPreviousPeriod = new(new DateOnly(2026, 3, 10), 50, 1);
    public static readonly DailySales FirstDayOfPeriod = new(new DateOnly(2026, 3, 11), 70, 2);
    public static readonly DailySales LastDayOfPeriod = new(new DateOnly(2026, 3, 20), 90, 5);
    public static readonly DailySales DayAfterPeriod = new(new DateOnly(2026, 3, 21), 2000, 200);

    public static readonly List<DailySales> All =
    [
        DayBeforePreviousPeriod,
        FirstDayOfPreviousPeriod,
        LastDayOfPreviousPeriod,
        FirstDayOfPeriod,
        LastDayOfPeriod,
        DayAfterPeriod
    ];
}
