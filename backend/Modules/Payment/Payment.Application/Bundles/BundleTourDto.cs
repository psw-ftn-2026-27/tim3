namespace Payment.Application.Bundles;

public sealed record BundleTourDto(Guid ProductId, Guid TourId, string Name, int PriceInEc);
