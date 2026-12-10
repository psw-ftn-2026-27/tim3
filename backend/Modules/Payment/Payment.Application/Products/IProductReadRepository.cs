using Payment.Application.BundleAuthoring;
using Payment.Application.Bundles;
using Payment.Application.CouponAuthoring;
using Payment.Application.ShoppingCart;

namespace Payment.Application.Products;

public interface IProductReadRepository
{
    Task<Dictionary<Guid, int>> GetPricesByTourIdsAsync(List<Guid> tourIds);
    Task<ProductForCartDto?> GetProductForCartAsync(Guid tourId);
    Task<Guid?> GetBundleProductIdAsync(Guid bundleId);
    Task<List<ProductForCouponDto>> GetPaidByAuthorAsync(Guid authorId);
    Task<List<BundleTourDto>> GetToursForBundleAsync(Guid authorId, string name);
}
