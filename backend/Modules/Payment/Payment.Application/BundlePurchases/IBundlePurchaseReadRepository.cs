using Payment.Application.BundlePurchasing;
using Shared.Domain;

namespace Payment.Application.BundlePurchases;

public interface IBundlePurchaseReadRepository
{
    Task<PageResult<PurchasedBundleDto>> GetByBuyerAsync(Guid buyerId, int page, int pageSize);
    Task<PurchasedBundleDto?> GetByBundleAsync(Guid buyerId, Guid bundleId);
}
