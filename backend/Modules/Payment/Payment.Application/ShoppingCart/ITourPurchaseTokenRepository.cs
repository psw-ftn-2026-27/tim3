using Payment.Domain.TourPurchases;

namespace Payment.Application.ShoppingCart;

public interface ITourPurchaseTokenRepository
{
    Task<List<Guid>> GetPurchasedTourIdsAsync(Guid buyerId);
    Task<List<Guid>> GetUsedCouponIdsAsync(Guid buyerId);
    Task<bool> ExistsAsync(Guid buyerId, Guid tourId);
    Task<Dictionary<DateOnly, int>> CountByDayAsync(DateOnly from, DateOnly to);
    Task<Dictionary<Guid, int>> CountByTourAsync(List<Guid> tourIds, DateOnly from, DateOnly to);
    Task<List<TourPurchaseDto>> GetPurchasesAsync(DateOnly from, DateOnly to);
    void Add(TourPurchaseToken token);
}
