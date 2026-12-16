using Games.Application.PersonalGoals;
using Games.Domain.PersonalGoals;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.PersonalGoals;

internal sealed class PersonalGoalRepository : IPersonalGoalRepository
{
    private readonly GamesDbContext _dbContext;

    public PersonalGoalRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<List<PersonalGoal>> GetByExplorerAsync(Guid explorerId)
    {
        return _dbContext.PersonalGoals
            .Where(personalGoal => personalGoal.ExplorerId == explorerId)
            .ToListAsync();
    }

    public Task<PersonalGoal?> GetAsync(Guid explorerId, Guid personalGoalId)
    {
        return _dbContext.PersonalGoals
            .SingleOrDefaultAsync(personalGoal => personalGoal.Id == personalGoalId && personalGoal.ExplorerId == explorerId);
    }

    public void Add(PersonalGoal personalGoal)
    {
        _dbContext.PersonalGoals.Add(personalGoal);
    }

    public void Remove(PersonalGoal personalGoal)
    {
        _dbContext.PersonalGoals.Remove(personalGoal);
    }
}
