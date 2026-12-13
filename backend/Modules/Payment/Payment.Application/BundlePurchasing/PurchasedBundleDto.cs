using Payment.Domain.Bundles;

namespace Payment.Application.BundlePurchasing;

public sealed record PurchasedBundleDto(
    Guid BundleId, string Name, string Description, int TourCount, DateTime PurchasedAt, int PriceInEc,
    BundleStatus Status);
