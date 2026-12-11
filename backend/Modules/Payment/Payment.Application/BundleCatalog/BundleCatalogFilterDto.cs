namespace Payment.Application.BundleCatalog;

public sealed class BundleCatalogFilterDto
{
    public string? Name { get; init; }
    public bool Descending { get; init; }
    public double? Latitude { get; init; }
    public double? Longitude { get; init; }
    public double? RadiusInMetres { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}
