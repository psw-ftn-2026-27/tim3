using Microsoft.EntityFrameworkCore;
using Payment.Application.BundlePurchases;
using Payment.Application.BundlePurchasing;
using Payment.Domain.BundlePurchases;
using Shared.Domain;

namespace Payment.Infrastructure.Persistence.BundlePurchases;

internal sealed class BundlePurchaseReadRepository : IBundlePurchaseReadRepository
{
    private readonly PaymentDbContext _dbContext;

    public BundlePurchaseReadRepository(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PageResult<PurchasedBundleDto>> GetByBuyerAsync(Guid buyerId, int page, int pageSize)
    {
        var purchases = _dbContext.BundlePurchases.Where(purchase => purchase.BuyerId == buyerId);
        var summaries = ProjectSummaries(purchases);
        var totalCount = await summaries.CountAsync();
        var offset = (int)Math.Min((page - 1L) * pageSize, int.MaxValue);
        var items = await summaries.Skip(offset).Take(pageSize).ToListAsync();

        return new PageResult<PurchasedBundleDto>(items, totalCount);
    }

    public Task<PurchasedBundleDto?> GetByBundleAsync(Guid buyerId, Guid bundleId)
    {
        return ProjectSummaries(_dbContext.BundlePurchases
            .Where(purchase => purchase.BuyerId == buyerId && purchase.BundleId == bundleId))
            .SingleOrDefaultAsync();
    }

    private IQueryable<PurchasedBundleDto> ProjectSummaries(IQueryable<BundlePurchase> purchases)
    {
        return from purchase in purchases
               join bundle in _dbContext.Bundles on purchase.BundleId equals bundle.Id
               orderby purchase.PurchasedAt descending, purchase.BundleId
               select new PurchasedBundleDto(
                   bundle.Id, bundle.Name, bundle.Description, EF.Property<List<Guid>>(bundle, "_productIds").Count,
                   purchase.PurchasedAt, purchase.PriceInEc, bundle.Status);
    }
}
