namespace Payment.Application.BundleAuthoring;

public sealed record BundleTourDto(Guid ProductId, Guid TourId, string Name, int PriceInEc);
