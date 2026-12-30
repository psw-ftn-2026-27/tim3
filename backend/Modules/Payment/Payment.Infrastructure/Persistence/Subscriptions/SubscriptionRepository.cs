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

    public Task<Subscription?> GetByIdAsync(Guid id)
    {
        return _dbContext.Subscriptions
            .Include(subscription => subscription.Periods)
            .SingleOrDefaultAsync(subscription => subscription.Id == id);
    }

    public Task<List<Guid>> GetIdsToSettleAsync(DateTime moment)
    {
        return _dbContext.Subscriptions
            .Where(subscription =>
                (subscription.Status == SubscriptionStatus.Active
                    && subscription.Periods.Max(period => period.Term.EndsAt) <= moment)
                || subscription.Periods.Any(period => period.Tier == SubscriptionTier.Epic
                    && period.Term.EndsAt <= moment
                    && period.PaidOutAt == null))
            .Select(subscription => subscription.Id)
            .ToListAsync();
    }

    public Task<List<Subscription>> GetAllAsync()
    {
        return _dbContext.Subscriptions.Include(subscription => subscription.Periods).ToListAsync();
    }

    public void Add(Subscription subscription)
    {
        _dbContext.Subscriptions.Add(subscription);
    }
}
