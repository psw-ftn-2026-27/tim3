using Microsoft.EntityFrameworkCore;
using Payment.Application.ShoppingCart;
using Payment.Domain.TourPurchases;

namespace Payment.Infrastructure.Persistence.TourPurchases;

internal sealed class TourPurchaseTokenRepository : ITourPurchaseTokenRepository
{
    private readonly PaymentDbContext _dbContext;

    public TourPurchaseTokenRepository(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<bool> ExistsAsync(Guid buyerId, Guid tourId)
    {
        return _dbContext.TourPurchaseTokens.AnyAsync(token => token.BuyerId == buyerId && token.TourId == tourId);
    }

    public Task<List<Guid>> GetPurchasedTourIdsAsync(Guid buyerId)
    {
        return _dbContext.TourPurchaseTokens
            .Where(token => token.BuyerId == buyerId)
            .Select(token => token.TourId)
            .ToListAsync();
    }

    public Task<List<Guid>> GetUsedCouponIdsAsync(Guid buyerId)
    {
        return _dbContext.TourPurchaseTokens
            .Where(token => token.BuyerId == buyerId && token.CouponId != null)
            .Select(token => token.CouponId!.Value)
            .ToListAsync();
    }

    public Task<Dictionary<DateOnly, int>> CountByDayAsync(DateOnly from, DateOnly to)
    {
        return _dbContext.TourPurchaseTokens
            .Where(token => DateOnly.FromDateTime(token.PurchasedAt) >= from
                && DateOnly.FromDateTime(token.PurchasedAt) <= to)
            .GroupBy(token => DateOnly.FromDateTime(token.PurchasedAt))
            .Select(day => new { Date = day.Key, Count = day.Count() })
            .ToDictionaryAsync(day => day.Date, day => day.Count);
    }

    public Task<Dictionary<Guid, int>> CountByTourAsync(List<Guid> tourIds, DateOnly from, DateOnly to)
    {
        return _dbContext.TourPurchaseTokens
            .Where(token => tourIds.Contains(token.TourId)
                && DateOnly.FromDateTime(token.PurchasedAt) >= from
                && DateOnly.FromDateTime(token.PurchasedAt) <= to)
            .GroupBy(token => token.TourId)
            .Select(tour => new { TourId = tour.Key, Count = tour.Count() })
            .ToDictionaryAsync(tour => tour.TourId, tour => tour.Count);
    }

    public Task<List<TourPurchaseDto>> GetPurchasesAsync(DateOnly from, DateOnly to)
    {
        return _dbContext.TourPurchaseTokens
            .Where(token => DateOnly.FromDateTime(token.PurchasedAt) >= from
                && DateOnly.FromDateTime(token.PurchasedAt) <= to)
            .Select(token => new TourPurchaseDto(token.BuyerId, token.TourId, token.PurchasedAt))
            .ToListAsync();
    }

    public void Add(TourPurchaseToken token)
    {
        _dbContext.TourPurchaseTokens.Add(token);
    }
}
