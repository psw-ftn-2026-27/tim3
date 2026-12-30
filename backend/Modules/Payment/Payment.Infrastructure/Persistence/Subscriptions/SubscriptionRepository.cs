using Microsoft.EntityFrameworkCore;
using Payment.Application.Subscriptions;
using Payment.Domain.Subscriptions;

namespace Payment.Infrastructure.Persistence.Subscriptions;

internal sealed class SubscriptionRepository : ISubscriptionRepository
{
    private readonly PaymentDbContext _dbContext;

    public SubscriptionRepository(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Subscription?> GetByBuyerIdAsync(Guid buyerId)
    {
        return _dbContext.Subscriptions
            .Include(subscription => subscription.Periods)
            .SingleOrDefaultAsync(subscription => subscription.BuyerId == buyerId);
    }

    public Task<List<Subscription>> GetDueAsync(DateTime moment)
    {
        return _dbContext.Subscriptions
            .Include(subscription => subscription.Periods)
            .Where(subscription => subscription.Status == SubscriptionStatus.Active
                && subscription.Periods.Max(period => period.Term.EndsAt) <= moment)
            .ToListAsync();
    }

    public void Add(Subscription subscription)
    {
        _dbContext.Subscriptions.Add(subscription);
    }
}
