using Microsoft.EntityFrameworkCore;
using Payment.Application.SubscriptionPayouts;
using Payment.Domain.SubscriptionPayouts;

namespace Payment.Infrastructure.Persistence.SubscriptionPayouts;

internal sealed class SubscriptionPayoutRepository : ISubscriptionPayoutRepository
{
    private readonly PaymentDbContext _dbContext;

    public SubscriptionPayoutRepository(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<List<SubscriptionPayout>> GetWithSharesOfAuthorAsync(Guid authorId)
    {
        return _dbContext.SubscriptionPayouts
            .Where(payout => payout.Shares.Any(share => share.AuthorId == authorId))
            .ToListAsync();
    }

    public Task<List<SubscriptionPayout>> GetAllAsync()
    {
        return _dbContext.SubscriptionPayouts.ToListAsync();
    }

    public void Add(SubscriptionPayout payout)
    {
        _dbContext.SubscriptionPayouts.Add(payout);
    }
}
