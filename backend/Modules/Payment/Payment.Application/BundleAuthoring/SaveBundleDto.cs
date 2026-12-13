namespace Payment.Application.BundleAuthoring;

public sealed record SaveBundleDto(string Name, string Description, int PriceInEc, List<Guid> ProductIds);
