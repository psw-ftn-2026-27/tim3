using Games.Domain.PersonalGoals;

namespace Games.Application.PersonalGoals;

public sealed record GoalTypeStatisticsDto(PersonalGoalType Type, double? FulfilledPercentage);
