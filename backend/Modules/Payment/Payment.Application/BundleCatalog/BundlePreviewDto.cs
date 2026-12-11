using Payment.Application.Bundles;

namespace Payment.Application.BundleCatalog;

public sealed record BundlePreviewDto(
    BundleSummaryDto Bundle, List<BundleTourDto> Tours, List<Guid> OwnedTourIds, int PersonalizedPriceInEc,
    Guid ProductId, bool IsPurchased);
