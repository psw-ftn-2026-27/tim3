namespace Payment.Application.PlatformEarnings;

public sealed record PlatformEarningsDto(
    long TotalInEc,
    long PurchaseCommissionInEc,
    long RareSubscriptionsInEc,
    long EpicCommissionInEc,
    long EpicWithoutPayoutInEc);
