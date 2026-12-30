using Games.Application.ExplorerClubSelections;
using Games.Domain.ExplorerClubSelections;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.ExplorerClubSelections;

internal sealed class ExplorerClubSelectionRepository : IExplorerClubSelectionRepository
{
    private readonly GamesDbContext _dbContext;

    public ExplorerClubSelectionRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<ExplorerClubSelection?> GetByExplorerAsync(Guid explorerId)
    {
        return _dbContext.ExplorerClubSelections
            .SingleOrDefaultAsync(explorerClubSelection => explorerClubSelection.ExplorerId == explorerId);
    }

    public void Add(ExplorerClubSelection explorerClubSelection)
    {
        _dbContext.ExplorerClubSelections.Add(explorerClubSelection);
    }
}
