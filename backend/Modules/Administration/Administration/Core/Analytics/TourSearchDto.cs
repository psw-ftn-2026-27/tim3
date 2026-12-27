namespace Administration.Core.Analytics;

// Both dates are included. A condition left out is null and does not limit the search.
public sealed class TourSearchDto
{
    public DateOnly From { get; init; }
    public DateOnly To { get; init; }
    public string? Name { get; init; }
    public int? MinRevenueInEc { get; init; }
    public double? MinCompletionPercent { get; init; }
    public TourSortColumn SortBy { get; init; } = TourSortColumn.Revenue;
    public bool Descending { get; init; } = true;
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}
