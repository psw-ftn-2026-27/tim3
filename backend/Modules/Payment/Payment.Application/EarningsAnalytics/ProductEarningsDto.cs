namespace Payment.Application.EarningsAnalytics;

// TourId is set for a tour and BundleId for a bundle.
public sealed record ProductEarningsDto(
    Guid ProductId,
    Guid? TourId,
    Guid? BundleId,
    string Name,
    long TourSalesInEc,
    long BundleSalesInEc,
    long EpicSubscriptionsInEc,
    long TotalInEc);
