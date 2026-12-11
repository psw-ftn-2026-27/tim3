using Payment.Application.BundlePurchases;
using Payment.Application.Bundles;
using Payment.Application.Products;
using Payment.Application.ShoppingCart;
using Payment.Domain.Bundles;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Payment.Application.BundleCatalog;

public sealed class BundleCatalogQueries
{
    private readonly IBundleReadRepository _bundles;
    private readonly ITourAvailability _tourAvailability;
    private readonly ITourPurchaseTokenRepository _tokens;
    private readonly IProductReadRepository _products;
    private readonly IBundlePurchaseRepository _purchases;

    public BundleCatalogQueries(
        IBundleReadRepository bundles,
        ITourAvailability tourAvailability,
        ITourPurchaseTokenRepository tokens,
        IProductReadRepository products,
        IBundlePurchaseRepository purchases)
    {
        _bundles = bundles;
        _tourAvailability = tourAvailability;
        _tokens = tokens;
        _products = products;
        _purchases = purchases;
    }

    public async Task<PageResult<BundleSummaryDto>> GetPublishedBundlesAsync(BundleCatalogFilterDto filter)
    {
        var area = BundleSearchArea.FromOptionalFilter(filter.Latitude, filter.Longitude, filter.RadiusInMetres);

        var candidates = await _bundles.GetPublishedCandidatesAsync(filter.Name?.Trim() ?? "");
        var availableTourIds = await _tourAvailability.GetAvailableTourIdsAsync(
            candidates.SelectMany(candidate => candidate.TourIds).Distinct());
        var available = candidates.Where(candidate => candidate.TourIds.All(availableTourIds.Contains)).ToList();

        if (area is not null && available.Count > 0)
        {
            var tourIds = available.SelectMany(candidate => candidate.TourIds).Distinct().ToList();
            var starts = await _tourAvailability.GetPublicStartLocationsAsync(tourIds);
            available = available.Where(candidate => area.ContainsAny(candidate.TourIds
                .Where(starts.ContainsKey).Select(tourId => starts[tourId]))).ToList();
        }

        var bundles = available.Select(candidate => candidate.Bundle);
        var sorted = filter.Descending
            ? bundles.OrderByDescending(bundle => bundle.PriceInEc)
            : bundles.OrderBy(bundle => bundle.PriceInEc);

        var page = Math.Max(1, filter.Page);
        var pageSize = Math.Clamp(filter.PageSize, 1, 100);
        var offset = (int)Math.Min((page - 1L) * pageSize, int.MaxValue);
        var items = sorted.ThenBy(bundle => bundle.Id).Skip(offset).Take(pageSize).ToList();
        return new PageResult<BundleSummaryDto>(items, available.Count);
    }

    public async Task<BundlePreviewDto> GetBundlePreviewAsync(Guid buyerId, Guid bundleId)
    {
        var details = await _bundles.GetPublishedDetailsAsync(bundleId)
            ?? throw new NotFoundException("The bundle is not available.");
        var available = await _tourAvailability.GetAvailableTourIdsAsync(details.Tours.Select(tour => tour.TourId));
        if (details.Tours.Any(tour => !available.Contains(tour.TourId)))
        {
            throw new NotFoundException("The bundle is not available.");
        }

        var productId = await _products.GetBundleProductIdAsync(bundleId)
            ?? throw new NotFoundException("The bundle is not available.");
        var purchasedTourIds = (await _tokens.GetPurchasedTourIdsAsync(buyerId)).ToHashSet();
        var ownedTours = details.Tours.Where(tour => purchasedTourIds.Contains(tour.TourId)).ToList();
        var personalizedPrice = BundlePricing.Personalize(details.Bundle.PriceInEc, ownedTours.Select(tour => tour.PriceInEc));
        return new BundlePreviewDto(details.Bundle, details.Tours, ownedTours.Select(tour => tour.TourId).ToList(),
            personalizedPrice, productId, await _purchases.ExistsAsync(buyerId, bundleId));
    }
}
