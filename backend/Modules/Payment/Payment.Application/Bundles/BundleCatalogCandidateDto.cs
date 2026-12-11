namespace Payment.Application.Bundles;

public sealed record BundleCatalogCandidateDto(BundleSummaryDto Bundle, List<Guid> TourIds);
