namespace Payment.Application.BundleAuthoring;

public sealed record EligibleBundleTourDto(Guid ProductId, Guid TourId, string Name, int PriceInEc, bool IsAvailable);
