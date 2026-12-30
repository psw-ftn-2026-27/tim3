namespace Payment.Application.EarningsAnalytics;

// Everything the author earned, by source and by product, with the trials of the author's tours.
// AverageSaleInEc is null without sales.
public sealed record EarningsDto(
    long TotalInEc,
    long TourSalesInEc,
    long BundleSalesInEc,
    long EpicSubscriptionsInEc,
    int SaleCount,
    long? AverageSaleInEc,
    List<ProductEarningsDto> Products,
    TrialAnalyticsDto Trials);
