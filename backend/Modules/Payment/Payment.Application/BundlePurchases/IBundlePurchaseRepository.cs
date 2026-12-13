using Payment.Domain.BundlePurchases;

namespace Payment.Application.BundlePurchases;

public interface IBundlePurchaseRepository
{
    Task<bool> ExistsAsync(Guid buyerId, Guid bundleId);
    Task<List<Guid>> GetPurchasedBundleIdsAsync(Guid buyerId);
    Task<List<Guid>> GetUsedCouponIdsAsync(Guid buyerId);
    void Add(BundlePurchase purchase);
}
