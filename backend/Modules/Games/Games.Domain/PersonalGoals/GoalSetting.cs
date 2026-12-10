using Games.Domain.ExplorerExperiences;
using Shared.Domain.Exceptions;

namespace Games.Domain.PersonalGoals;

// P1 needs the status of all the explorer's goals, not only the new one, so it lives here.
public sealed class GoalSetting
{
    public const int MaxActiveGoals = 5;

    // P1, P9: fulfilled and expired goals do not take one of the places. The new goal itself is checked by
    // its own constructor, so only the explorer's other goals are needed here.
    public void EnsureCanSet(IReadOnlyList<PersonalGoal> explorerGoals, IReadOnlyList<ExperienceGain> gains, DateTime now)
    {
        var activeGoals = explorerGoals.Count(goal => goal.StatusAt(gains, now) == PersonalGoalStatus.Active);
        if (activeGoals >= MaxActiveGoals)
        {
            throw new DomainException($"You can have at most {MaxActiveGoals} active goals.");
        }
    }
}
