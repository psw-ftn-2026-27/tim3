namespace Games.Domain.PersonalGoals;

public sealed record GoalStatisticsResult(
    IReadOnlyDictionary<PersonalGoalType, double?> FulfilledPercentageByType,
    TimeSpan? AverageFulfillmentTime);
