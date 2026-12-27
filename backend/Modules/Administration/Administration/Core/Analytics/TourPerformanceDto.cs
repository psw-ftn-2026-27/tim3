namespace Administration.Core.Analytics;

// Revenue does not include bundles. CompletionPercent is null when nobody started the tour in the period.
public sealed record TourPerformanceDto(
    Guid TourId,
    string Name,
    TourStatus Status,
    long RevenueInEc,
    int SoldTours,
    double? CompletionPercent);
