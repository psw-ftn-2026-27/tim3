using Games.Domain.PersonalGoals;

namespace Games.Application.PersonalGoals;

public interface IPersonalGoalRepository
{
    Task<List<PersonalGoal>> GetByExplorerAsync(Guid explorerId);
    void Add(PersonalGoal personalGoal);
}
