using Payment.Domain.Subscriptions;

namespace Payment.Application.Subscriptions;

public interface ISubscriptionRepository
{
    Task<Subscription?> GetByBuyerIdAsync(Guid buyerId);
    // Active subscriptions whose last period ended by the moment.
    Task<List<Subscription>> GetDueAsync(DateTime moment);
    void Add(Subscription subscription);
}
