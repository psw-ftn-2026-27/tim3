using Payment.Application.BundlePurchases;
using Payment.Application.Bundles;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Payment.Application.BundlePurchasing;

public sealed class BundlePurchasingQueries
{
    private readonly IBundlePurchaseReadRepository _purchases;
    private readonly IBundleReadRepository _bundles;

    public BundlePurchasingQueries(IBundlePurchaseReadRepository purchases, IBundleReadRepository bundles)
    {
        _purchases = purchases;
        _bundles = bundles;
    }

    public Task<PageResult<PurchasedBundleDto>> GetMyPurchasedBundlesAsync(Guid buyerId, int page, int pageSize)
    {
        return _purchases.GetByBuyerAsync(buyerId, Math.Max(1, page), Math.Clamp(pageSize, 1, 100));
    }

    public async Task<PurchasedBundleDetailsDto> GetPurchasedBundleDetailsAsync(Guid buyerId, Guid bundleId)
    {
        var purchase = await _purchases.GetByBundleAsync(buyerId, bundleId)
            ?? throw new NotFoundException("Purchased bundle not found.");
        var bundle = await _bundles.GetDetailsAsync(bundleId)
            ?? throw new NotFoundException("Purchased bundle not found.");

        var tours = bundle.Tours.Select(tour => new PurchasedBundleTourDto(tour.TourId, tour.Name)).ToList();
        return new PurchasedBundleDetailsDto(purchase, tours);
    }
}
