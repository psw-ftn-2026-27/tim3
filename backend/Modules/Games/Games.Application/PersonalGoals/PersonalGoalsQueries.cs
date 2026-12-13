using Games.Application.ExplorerExperiences;
using Games.Domain.ExplorerExperiences;
using Games.Domain.PersonalGoals;

namespace Games.Application.PersonalGoals;

public sealed class PersonalGoalsQueries
{
    private readonly ExperienceGainsLoader _experienceGainsLoader;
    private readonly IPersonalGoalRepository _personalGoalRepository;
    private readonly GoalStatistics _goalStatistics;

    public PersonalGoalsQueries(
        ExperienceGainsLoader experienceGainsLoader,
        IPersonalGoalRepository personalGoalRepository,
        GoalStatistics goalStatistics)
    {
        _experienceGainsLoader = experienceGainsLoader;
        _personalGoalRepository = personalGoalRepository;
        _goalStatistics = goalStatistics;
    }

    public async Task<PersonalGoalsDto> GetGoalsAsync(Guid explorerId)
    {
        var goals = await _personalGoalRepository.GetByExplorerAsync(explorerId);
        var gains = await _experienceGainsLoader.LoadAsync(explorerId);
        var now = DateTime.UtcNow;

        var goalDtos = goals
            .Select(goal => new PersonalGoalDto(goal.Id, goal.Type, goal.ChallengeType, goal.TargetValue,
                goal.Progress(gains), goal.CreatedAt, goal.Deadline, goal.StatusAt(gains, now), goal.FulfilledAt(gains)))
            .ToList();
        var active = goalDtos
            .Where(goal => goal.Status == PersonalGoalStatus.Active)
            .OrderBy(goal => goal.Deadline)
            .ToList();
        var history = goalDtos
            .Where(goal => goal.Status != PersonalGoalStatus.Active)
            .OrderByDescending(goal => goal.FulfilledAt ?? goal.Deadline)
            .ToList();

        var statistics = _goalStatistics.For(goals, gains, now);
        var statisticsDto = new GoalStatisticsDto(
            statistics.FulfilledPercentageByType
                .Select(entry => new GoalTypeStatisticsDto(entry.Key, entry.Value))
                .ToList(),
            statistics.AverageFulfillmentTime?.TotalHours);

        return new PersonalGoalsDto(active, history, statisticsDto);
    }
}
