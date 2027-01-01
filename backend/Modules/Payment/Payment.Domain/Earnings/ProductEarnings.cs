namespace Payment.Domain.Earnings;

// What one product of the author earned, by source. A tour earns from its sales and from Epic,
// a bundle only from its sales.
public sealed record ProductEarnings(Guid ProductId, long TourSalesInEc, long BundleSalesInEc, long EpicSubscriptionsInEc)
{
    public long TotalInEc => TourSalesInEc + BundleSalesInEc + EpicSubscriptionsInEc;
}
