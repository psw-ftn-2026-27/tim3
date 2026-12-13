using Games.Application.ExplorerExperiences;
using Games.Domain.ExplorerExperiences;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.ExplorerExperiences;

internal sealed class ExplorerExperienceRepository : IExplorerExperienceRepository
{
    private readonly GamesDbContext _dbContext;

    public ExplorerExperienceRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<ExplorerExperience?> GetAsync(Guid explorerId)
    {
        return _dbContext.ExplorerExperiences.FirstOrDefaultAsync(explorerExperience =>
            explorerExperience.ExplorerId == explorerId);
    }

    public void Add(ExplorerExperience explorerExperience)
    {
        _dbContext.ExplorerExperiences.Add(explorerExperience);
    }
}
