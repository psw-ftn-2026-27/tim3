using Identity.Core.BanHistories;
using Microsoft.EntityFrameworkCore;

namespace Identity.Infrastructure.BanHistories;

internal sealed class BanHistoryRepository : IBanHistoryRepository
{
    private readonly IdentityModuleDbContext _dbContext;

    public BanHistoryRepository(IdentityModuleDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<BanHistory?> GetByUserAsync(Guid userId)
    {
        return _dbContext.BanHistories
            .Include(history => history.Bans)
            .SingleOrDefaultAsync(history => history.UserId == userId);
    }

    public void Add(BanHistory history)
    {
        _dbContext.BanHistories.Add(history);
    }
}
