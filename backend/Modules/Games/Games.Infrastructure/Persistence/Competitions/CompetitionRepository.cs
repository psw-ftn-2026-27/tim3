using Games.Application.Competitions;
using Games.Domain.Competitions;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.Competitions;

internal sealed class CompetitionRepository : ICompetitionRepository
{
    private readonly GamesDbContext _dbContext;

    public CompetitionRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Competition?> GetByIdAsync(Guid id)
    {
        return _dbContext.Competitions.FirstOrDefaultAsync(competition => competition.Id == id);
    }

    public void Add(Competition competition)
    {
        _dbContext.Competitions.Add(competition);
    }

    public void Remove(Competition competition)
    {
        _dbContext.Competitions.Remove(competition);
    }
}
