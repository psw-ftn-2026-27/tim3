using Payment.Application.BundleAuthoring;
using Payment.Application.Bundles;
using Payment.Application.CouponAuthoring;
using Payment.Application.PartnerCampaignAuthoring;
using Payment.Application.ShoppingCart;
using Payment.Application.TourTrial;

namespace Payment.Application.Products;

public interface IProductReadRepository
{
    Task<Dictionary<Guid, int>> GetPricesByTourIdsAsync(List<Guid> tourIds);
    Task<ProductForCartDto?> GetProductForCartAsync(Guid tourId);
    Task<Guid?> GetBundleProductIdAsync(Guid bundleId);
    Task<List<ProductForCouponDto>> GetPaidByAuthorAsync(Guid authorId);
    Task<List<PartnerCampaignProductDto>> GetPaidToursForCampaignAsync(Guid authorId);
    Task<List<BundleTourDto>> GetToursForBundleAsync(Guid authorId, string name);
    Task<int?> GetTrialFreePartsAsync(Guid tourId);
    Task<TrialOfferDto?> GetTrialOfferAsync(Guid tourId);
}
