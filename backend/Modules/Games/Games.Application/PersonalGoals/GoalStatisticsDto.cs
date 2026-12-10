namespace Games.Application.PersonalGoals;

public sealed record GoalStatisticsDto(List<GoalTypeStatisticsDto> ByType, double? AverageFulfillmentHours);
