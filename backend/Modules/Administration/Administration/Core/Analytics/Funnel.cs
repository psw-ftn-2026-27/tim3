using Exploration.Contracts;
using Payment.Contracts;

namespace Administration.Core.Analytics;

// Follows the tours bought in a period from the purchase to the start and the completion. A purchase
// counts at most once in each step, however many times the tour was run.
public sealed record Funnel
{
    public int Purchased { get; }
    public int Started { get; }
    public int Completed { get; }

    // Null when no tour was started after its purchase.
    public double? AverageHoursToStart { get; }

    // Measured within the run completed first. Null when no tour was completed.
    public double? AverageHoursToCompletion { get; }

    // Shares of the previous step. Null when the previous step is empty.
    public double? StartedPercent => GetPercent(Started, Purchased);
    public double? CompletedPercent => GetPercent(Completed, Started);

    // The transition with the lowest percentage, the earlier one when they are equal. Null when nothing is lost.
    public FunnelTransition? BiggestLoss
    {
        get
        {
            if (Completed == Purchased)
            {
                return null;
            }

            return CompletedPercent is null || StartedPercent <= CompletedPercent
                ? FunnelTransition.PurchaseToStart
                : FunnelTransition.StartToCompletion;
        }
    }

    // Run times are needed for every purchase, also when the tour was never started.
    public Funnel(List<TourPurchase> purchases, List<TourRunTimes> runTimes)
    {
        var timesByUserTour = runTimes.ToDictionary(times => (times.UserId, times.TourId));
        var tours = purchases
            .Select(purchase => new { purchase.PurchasedAt, Times = timesByUserTour[(purchase.BuyerId, purchase.TourId)] })
            .ToList();

        Purchased = tours.Count;
        Started = tours.Count(tour => tour.Times.FirstStartedAt is not null);
        Completed = tours.Count(tour => tour.Times.CompletedRunEndedAt is not null);

        // A tour first started on a trial, before the purchase, has no time from the purchase to the start.
        AverageHoursToStart = GetAverageHours(tours
            .Where(tour => tour.Times.FirstStartedAt >= tour.PurchasedAt)
            .Select(tour => tour.Times.FirstStartedAt - tour.PurchasedAt));
        AverageHoursToCompletion = GetAverageHours(tours
            .Select(tour => tour.Times.CompletedRunEndedAt - tour.Times.CompletedRunStartedAt));
    }

    private static double? GetPercent(int count, int previousCount)
    {
        return previousCount == 0 ? null : count * 100.0 / previousCount;
    }

    // Missing times are left out. The average of no times is null.
    private static double? GetAverageHours(IEnumerable<TimeSpan?> times)
    {
        return times.Average(time => time?.TotalHours);
    }
}
