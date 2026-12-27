using Shared.Domain.Exceptions;

namespace Administration.Core.Analytics;

// Which tours the administrator wants to see and in what order. A condition left out is null.
public sealed record TourSearchCriteria
{
    public int? MinRevenueInEc { get; }
    public double? MinCompletionPercent { get; }
    public TourSortColumn SortBy { get; }
    public bool Descending { get; }

    public TourSearchCriteria(int? minRevenueInEc, double? minCompletionPercent, TourSortColumn sortBy, bool descending)
    {
        if (minRevenueInEc < 0)
        {
            throw new DomainException("The lowest revenue must not be negative.");
        }
        if (minCompletionPercent is < 0 or > 100 or double.NaN)
        {
            throw new DomainException("The lowest completion percentage must be between 0 and 100.");
        }

        MinRevenueInEc = minRevenueInEc;
        MinCompletionPercent = minCompletionPercent;
        SortBy = sortBy;
        Descending = descending;
    }

    // Tours with the same value are ordered by name and then by ID, so the order is always the same and
    // no tour appears on two pages. A tour without a completion percentage is last in both directions.
    public List<TourPerformance> Apply(IEnumerable<TourPerformance> tours)
    {
        var matching = tours.Where(Matches).OrderBy(tour => GetSortValue(tour) is null);
        var sorted = Descending
            ? matching.ThenByDescending(GetSortValue)
            : matching.ThenBy(GetSortValue);

        return sorted.ThenBy(tour => tour.Name).ThenBy(tour => tour.TourId).ToList();
    }

    // Comparing a percentage that does not exist is always false, so such a tour never meets that condition.
    private bool Matches(TourPerformance tour)
    {
        return (MinRevenueInEc is null || tour.RevenueInEc >= MinRevenueInEc)
            && (MinCompletionPercent is null || tour.CompletionPercent >= MinCompletionPercent);
    }

    private double? GetSortValue(TourPerformance tour)
    {
        return SortBy switch
        {
            TourSortColumn.SoldTours => tour.SoldTours,
            TourSortColumn.CompletionPercent => tour.CompletionPercent,
            _ => tour.RevenueInEc
        };
    }
}
