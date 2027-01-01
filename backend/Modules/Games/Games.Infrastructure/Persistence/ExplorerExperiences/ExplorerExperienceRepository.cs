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

    // One command may ask for the same total twice, for a challenge and for the race it is solved in, so a total
    // that was added but is not saved yet is found as well.
    public async Task<ExplorerExperience?> GetAsync(Guid explorerId)
    {
        return _dbContext.ExplorerExperiences.Local.FirstOrDefault(explorerExperience =>
                explorerExperience.ExplorerId == explorerId)
            ?? await _dbContext.ExplorerExperiences.FirstOrDefaultAsync(explorerExperience =>
                explorerExperience.ExplorerId == explorerId);
    }

    public void Add(ExplorerExperience explorerExperience)
    {
        _dbContext.ExplorerExperiences.Add(explorerExperience);
    }
}
