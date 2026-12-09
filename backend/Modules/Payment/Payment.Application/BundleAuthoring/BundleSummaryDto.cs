using Payment.Domain.Bundles;

namespace Payment.Application.BundleAuthoring;

public sealed record BundleSummaryDto(
    Guid Id, string Name, string Description, int PriceInEc, BundleStatus Status, int TourCount, long RegularPriceInEc)
{
    public long SavingsInEc => RegularPriceInEc - PriceInEc;
    public decimal SavingsPercent => RegularPriceInEc == 0 ? 0 : 100m * SavingsInEc / RegularPriceInEc;
}
