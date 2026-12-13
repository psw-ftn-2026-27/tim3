namespace Games.Application.PersonalGoals;

public sealed record PersonalGoalsDto(List<PersonalGoalDto> Active, List<PersonalGoalDto> History, GoalStatisticsDto Statistics);
