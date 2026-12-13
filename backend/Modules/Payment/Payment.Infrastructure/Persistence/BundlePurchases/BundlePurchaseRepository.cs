using Microsoft.EntityFrameworkCore;
using Payment.Application.BundlePurchases;
using Payment.Domain.BundlePurchases;

namespace Payment.Infrastructure.Persistence.BundlePurchases;

internal sealed class BundlePurchaseRepository : IBundlePurchaseRepository
{
    private readonly PaymentDbContext _dbContext;

    public BundlePurchaseRepository(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<bool> ExistsAsync(Guid buyerId, Guid bundleId)
    {
        return _dbContext.BundlePurchases.AnyAsync(purchase => purchase.BuyerId == buyerId && purchase.BundleId == bundleId);
    }

    public Task<List<Guid>> GetPurchasedBundleIdsAsync(Guid buyerId)
    {
        return _dbContext.BundlePurchases.Where(purchase => purchase.BuyerId == buyerId)
            .Select(purchase => purchase.BundleId).ToListAsync();
    }

    public Task<List<Guid>> GetUsedCouponIdsAsync(Guid buyerId)
    {
        return _dbContext.BundlePurchases.Where(purchase => purchase.BuyerId == buyerId && purchase.CouponId != null)
            .Select(purchase => purchase.CouponId!.Value).ToListAsync();
    }

    public void Add(BundlePurchase purchase)
    {
        _dbContext.BundlePurchases.Add(purchase);
    }
}
