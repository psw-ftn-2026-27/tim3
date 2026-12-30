using Microsoft.EntityFrameworkCore;
using Payment.Application.Subscriptions;
using Payment.Domain.Subscriptions;

namespace Payment.Infrastructure.Persistence.Subscriptions;

internal sealed class SubscriptionPricesRepository : ISubscriptionPricesRepository
{
    private readonly PaymentDbContext _dbContext;

    public SubscriptionPricesRepository(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<SubscriptionPrices> GetAsync()
    {
        return _dbContext.SubscriptionPrices.SingleAsync();
    }
}
