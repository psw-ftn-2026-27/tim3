using Microsoft.EntityFrameworkCore;
using Payment.Application.BundleAuthoring;
using Payment.Application.Bundles;
using Payment.Application.CouponAuthoring;
using Payment.Application.PartnerCampaignAuthoring;
using Payment.Application.Products;
using Payment.Application.ShoppingCart;
using Payment.Application.TourTrial;
using Payment.Domain.Trials;
using Payment.Domain.Products;

namespace Payment.Infrastructure.Persistence.Products;

internal sealed class ProductReadRepository : IProductReadRepository
{
    private readonly PaymentDbContext _dbContext;

    public ProductReadRepository(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Dictionary<Guid, int>> GetPricesByTourIdsAsync(List<Guid> tourIds)
    {
        return _dbContext.Products
            .Where(product => product.BundleId == null && tourIds.Contains(product.TourId))
            .Select(product => new { product.TourId, product.PriceInEc })
            .ToDictionaryAsync(product => product.TourId, product => product.PriceInEc);
    }

    public Task<Guid?> GetBundleProductIdAsync(Guid bundleId)
    {
        return _dbContext.Products.Where(product => product.BundleId == bundleId && !product.IsWithdrawn)
            .Select(product => (Guid?)product.Id).SingleOrDefaultAsync();
    }

    public Task<ProductForCartDto?> GetProductForCartAsync(Guid tourId)
    {
        return _dbContext.Products
            .Where(product => product.BundleId == null && product.TourId == tourId)
            .Select(product => new ProductForCartDto(product.TourId, product.Name, product.PriceInEc))
            .SingleOrDefaultAsync();
    }

    public Task<List<BundleTourDto>> GetToursForBundleAsync(Guid authorId, string name)
    {
        var normalizedName = name.ToUpperInvariant();
        return _dbContext.Products
            .Where(product => product.BundleId == null && product.AuthorId == authorId
                && product.Name.ToUpper().Contains(normalizedName))
            .OrderBy(product => product.Name)
            .ThenBy(product => product.Id)
            .Select(product => new BundleTourDto(product.Id, product.TourId, product.Name, product.PriceInEc))
            .ToListAsync();
    }

    public Task<List<ProductForCouponDto>> GetPaidByAuthorAsync(Guid authorId)
    {
        return PaidToursByAuthor(authorId)
            .Select(product => new ProductForCouponDto(product.Id, product.TourId, product.Name, product.PriceInEc))
            .ToListAsync();
    }

    public Task<List<PartnerCampaignProductDto>> GetPaidToursForCampaignAsync(Guid authorId)
    {
        return PaidToursByAuthor(authorId)
            .Select(product => new PartnerCampaignProductDto(product.Id, product.TourId, product.Name, product.PriceInEc))
            .ToListAsync();
    }

    private IQueryable<Product> PaidToursByAuthor(Guid authorId)
    {
        return _dbContext.Products
            .Where(product => product.BundleId == null && product.AuthorId == authorId && product.PriceInEc > 0)
            .OrderBy(product => product.Name);
    }

    public Task<int?> GetTrialFreePartsAsync(Guid tourId)
    {
        return _dbContext.Products
            .Where(product => product.BundleId == null && product.TourId == tourId)
            .Select(product => product.TrialOffer == null ? null : (int?)product.TrialOffer.FreeParts)
            .SingleOrDefaultAsync();
    }

    public Task<TrialOfferDto?> GetTrialOfferAsync(Guid tourId)
    {
        return _dbContext.Products
            .Where(product => product.BundleId == null && product.TourId == tourId && product.TrialOffer != null)
            .Select(product => new TrialOfferDto(
                product.TourId, product.Name, product.PriceInEc, product.TrialOffer!.FreeParts, Trial.DurationInDays))
            .SingleOrDefaultAsync();
    }
}
