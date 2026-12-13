using Games.Application.ExplorerExperiences;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.ExplorerExperiences;

internal sealed class ExplorerExperienceReadRepository : IExplorerExperienceReadRepository
{
    private readonly GamesDbContext _dbContext;

    public ExplorerExperienceReadRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<int?> GetTotalAsync(Guid explorerId)
    {
        return _dbContext.ExplorerExperiences
            .Where(explorerExperience => explorerExperience.ExplorerId == explorerId)
            .Select(explorerExperience => (int?)explorerExperience.TotalExperience)
            .FirstOrDefaultAsync();
    }
}
