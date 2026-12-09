namespace Payment.Application.BundleAuthoring;

public sealed record BundleDetailsDto(BundleSummaryDto Bundle, List<BundleTourDto> Tours);
