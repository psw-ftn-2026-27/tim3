using Games.Domain.ExplorerExperiences;

namespace Games.Domain.PersonalGoals;

// P10, P11, P13, P14: the statistics span several goals, so they live here. Active goals are left out,
// because their outcome is not known yet, and a value without data is null.
public sealed class GoalStatistics
{
    public GoalStatisticsResult For(IReadOnlyList<PersonalGoal> goals, IReadOnlyList<ExperienceGain> gains, DateTime now)
    {
        var fulfilledPercentageByType = new Dictionary<PersonalGoalType, double?>();
        foreach (var type in Enum.GetValues<PersonalGoalType>())
        {
            var statuses = goals
                .Where(goal => goal.Type == type)
                .Select(goal => goal.StatusAt(gains, now))
                .Where(status => status != PersonalGoalStatus.Active)
                .ToList();
            fulfilledPercentageByType[type] = statuses.Count == 0
                ? null
                : 100.0 * statuses.Count(status => status == PersonalGoalStatus.Fulfilled) / statuses.Count;
        }

        var fulfillmentTimes = goals
            .Select(goal => goal.FulfilledAt(gains) - goal.CreatedAt)
            .OfType<TimeSpan>()
            .ToList();
        TimeSpan? averageFulfillmentTime = fulfillmentTimes.Count == 0
            ? null
            : TimeSpan.FromTicks((long)fulfillmentTimes.Average(time => time.Ticks));

        return new GoalStatisticsResult(fulfilledPercentageByType, averageFulfillmentTime);
    }
}
