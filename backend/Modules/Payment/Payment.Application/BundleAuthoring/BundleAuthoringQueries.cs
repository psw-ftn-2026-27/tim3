using Payment.Application.Bundles;
using Payment.Application.Products;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Payment.Application.BundleAuthoring;

public sealed class BundleAuthoringQueries
{
    private readonly IBundleReadRepository _bundles;
    private readonly IProductReadRepository _products;
    private readonly ITourAvailability _tourAvailability;

    public BundleAuthoringQueries(IBundleReadRepository bundles, IProductReadRepository products, ITourAvailability tourAvailability)
    {
        _bundles = bundles;
        _products = products;
        _tourAvailability = tourAvailability;
    }

    public Task<PageResult<BundleSummaryDto>> GetMyBundlesAsync(Guid authorId, int page, int pageSize)
    {
        return _bundles.GetByAuthorAsync(authorId, Math.Max(1, page), Math.Clamp(pageSize, 1, 100));
    }

    public async Task<BundleDetailsDto> GetBundleDetailsAsync(Guid authorId, Guid bundleId)
    {
        return await _bundles.GetByIdAsync(bundleId, authorId)
            ?? throw new NotFoundException("The bundle was not found.");
    }

    public async Task<List<EligibleBundleTourDto>> GetEligibleToursAsync(Guid authorId, string? name)
    {
        var products = await _products.GetToursForBundleAsync(authorId, name?.Trim() ?? "");
        var available = await _tourAvailability.GetAvailableTourIdsAsync(products.Select(product => product.TourId));
        return products.Select(product => new EligibleBundleTourDto(
            product.ProductId, product.TourId, product.Name, product.PriceInEc, available.Contains(product.TourId))).ToList();
    }
}
