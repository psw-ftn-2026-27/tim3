namespace Payment.Application.Bundles;

public sealed record BundleDetailsDto(BundleSummaryDto Bundle, List<BundleTourDto> Tours);
