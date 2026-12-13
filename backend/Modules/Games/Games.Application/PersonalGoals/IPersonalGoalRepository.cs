using Games.Domain.PersonalGoals;

namespace Games.Application.PersonalGoals;

public interface IPersonalGoalRepository
{
    Task<List<PersonalGoal>> GetByExplorerAsync(Guid explorerId);
    Task<PersonalGoal?> GetAsync(Guid explorerId, Guid personalGoalId);
    void Add(PersonalGoal personalGoal);
    void Remove(PersonalGoal personalGoal);
}
