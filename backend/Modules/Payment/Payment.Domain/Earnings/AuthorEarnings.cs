namespace Payment.Domain.Earnings;

// Analytics P2: the total is the sum of the sources. AverageSaleInEc is null without sales.
public sealed record AuthorEarnings(
    long TourSalesInEc,
    long BundleSalesInEc,
    long EpicSubscriptionsInEc,
    int SaleCount,
    long? AverageSaleInEc,
    IReadOnlyList<ProductEarnings> Products)
{
    public long TotalInEc => TourSalesInEc + BundleSalesInEc + EpicSubscriptionsInEc;
}
