using Exploration.Contracts;
using Payment.Contracts;

namespace Administration.Core.Analytics;

// How one tour did in a period: what it sold and how many of the users who started it completed it.
public sealed record TourPerformance
{
    public Guid TourId { get; }
    public string Name { get; }
    public TourStatus Status { get; }
    public long RevenueInEc { get; }
    public int SoldTours { get; }

    // Null when nobody started the tour in the period.
    public double? CompletionPercent { get; }

    public TourPerformance(TourRunCounts runs, TourSales sales)
    {
        TourId = runs.TourId;
        Name = runs.Name;
        Status = runs.Status == TourPublicationStatus.Archived ? TourStatus.Archived : TourStatus.Published;
        RevenueInEc = sales.RevenueInEc;
        SoldTours = sales.SoldTours;
        CompletionPercent = runs.StartedUsers == 0 ? null : runs.CompletedUsers * 100.0 / runs.StartedUsers;
    }
}
