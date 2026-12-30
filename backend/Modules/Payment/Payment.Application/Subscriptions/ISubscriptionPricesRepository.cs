using Payment.Domain.Subscriptions;

namespace Payment.Application.Subscriptions;

public interface ISubscriptionPricesRepository
{
    // The one row with the current prices, written by a migration.
    Task<SubscriptionPrices> GetAsync();
}
