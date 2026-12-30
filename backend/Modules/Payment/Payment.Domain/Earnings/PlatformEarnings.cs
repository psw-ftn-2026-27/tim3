namespace Payment.Domain.Earnings;

// Platform P3: the total is the sum of the sources.
public sealed record PlatformEarnings(
    long PurchaseCommissionInEc,
    long RareSubscriptionsInEc,
    long EpicCommissionInEc,
    long EpicWithoutPayoutInEc)
{
    public long TotalInEc => PurchaseCommissionInEc + RareSubscriptionsInEc + EpicCommissionInEc + EpicWithoutPayoutInEc;
}
