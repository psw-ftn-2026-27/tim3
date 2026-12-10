using Games.Application.LocationChallengeParticipations;
using Games.Application.QuizParticipations;
using Games.Application.SocialChallengeExecutions;
using Games.Application.ThematicChallengeParticipations;
using Games.Domain.ExplorerExperiences;
using Games.Domain.PersonalGoals;

namespace Games.Application.PersonalGoals;

public sealed class PersonalGoalsQueries
{
    private readonly IPersonalGoalRepository _personalGoalRepository;
    private readonly IQuizParticipationRepository _quizParticipationRepository;
    private readonly ILocationChallengeParticipationRepository _locationChallengeParticipationRepository;
    private readonly ISocialChallengeExecutionRepository _socialChallengeExecutionRepository;
    private readonly IThematicChallengeParticipationRepository _thematicChallengeParticipationRepository;
    private readonly ExperienceRecord _experienceRecord;
    private readonly GoalStatistics _goalStatistics;

    public PersonalGoalsQueries(
        IPersonalGoalRepository personalGoalRepository,
        IQuizParticipationRepository quizParticipationRepository,
        ILocationChallengeParticipationRepository locationChallengeParticipationRepository,
        ISocialChallengeExecutionRepository socialChallengeExecutionRepository,
        IThematicChallengeParticipationRepository thematicChallengeParticipationRepository,
        ExperienceRecord experienceRecord,
        GoalStatistics goalStatistics)
    {
        _personalGoalRepository = personalGoalRepository;
        _quizParticipationRepository = quizParticipationRepository;
        _locationChallengeParticipationRepository = locationChallengeParticipationRepository;
        _socialChallengeExecutionRepository = socialChallengeExecutionRepository;
        _thematicChallengeParticipationRepository = thematicChallengeParticipationRepository;
        _experienceRecord = experienceRecord;
        _goalStatistics = goalStatistics;
    }

    public async Task<PersonalGoalsDto> GetGoalsAsync(Guid explorerId)
    {
        var goals = await _personalGoalRepository.GetByExplorerAsync(explorerId);
        var gains = await LoadGainsAsync(explorerId);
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

    private async Task<IReadOnlyList<ExperienceGain>> LoadGainsAsync(Guid explorerId)
    {
        var quizParticipations = await _quizParticipationRepository.GetByExplorerAsync(explorerId);
        var locationChallengeParticipations = await _locationChallengeParticipationRepository.GetByExplorerAsync(explorerId);
        var socialChallengeExecutions = await _socialChallengeExecutionRepository.GetByExplorerAsync(explorerId);
        var thematicChallengeParticipations = await _thematicChallengeParticipationRepository.GetByExplorerAsync(explorerId);

        return _experienceRecord.Gains(explorerId, quizParticipations, locationChallengeParticipations, socialChallengeExecutions,
            thematicChallengeParticipations);
    }
}
