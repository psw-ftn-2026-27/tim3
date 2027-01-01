using Payment.Domain.Subscriptions;

namespace Payment.Application.Subscriptions;

public interface ISubscriptionRepository
{
    Task<Subscription?> GetByIdAsync(Guid id);
    Task<Subscription?> GetByBuyerIdAsync(Guid buyerId);
    // Active subscriptions whose last period ended by the moment, and subscriptions with an ended
    // Epic period that was not paid out yet, whatever their status.
    Task<List<Guid>> GetIdsToSettleAsync(DateTime moment);
    Task<List<Subscription>> GetAllAsync();
    void Add(Subscription subscription);
}
