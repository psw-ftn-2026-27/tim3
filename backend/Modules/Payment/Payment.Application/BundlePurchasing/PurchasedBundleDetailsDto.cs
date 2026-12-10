namespace Payment.Application.BundlePurchasing;

public sealed record PurchasedBundleDetailsDto(PurchasedBundleDto Bundle, List<PurchasedBundleTourDto> Tours);

public sealed record PurchasedBundleTourDto(Guid TourId, string Name);
