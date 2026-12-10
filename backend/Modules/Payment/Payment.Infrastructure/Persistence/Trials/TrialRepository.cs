using Microsoft.EntityFrameworkCore;
using Payment.Application.Trials;
using Payment.Domain.Trials;

namespace Payment.Infrastructure.Persistence.Trials;

internal sealed class TrialRepository : ITrialRepository
{
    private readonly PaymentDbContext _dbContext;

    public TrialRepository(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Trial?> GetAsync(Guid buyerId, Guid tourId)
    {
        return _dbContext.Trials.SingleOrDefaultAsync(trial => trial.BuyerId == buyerId && trial.TourId == tourId);
    }

    public void Add(Trial trial)
    {
        _dbContext.Trials.Add(trial);
    }
}
