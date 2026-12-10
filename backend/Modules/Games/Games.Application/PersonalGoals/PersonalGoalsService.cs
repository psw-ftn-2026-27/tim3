using Games.Application.LocationChallengeParticipations;
using Games.Application.QuizParticipations;
using Games.Application.SocialChallengeExecutions;
using Games.Application.ThematicChallengeParticipations;
using Games.Domain.ExplorerExperiences;
using Games.Domain.PersonalGoals;

namespace Games.Application.PersonalGoals;

public sealed class PersonalGoalsService
{
    private readonly IPersonalGoalRepository _personalGoalRepository;
    private readonly IQuizParticipationRepository _quizParticipationRepository;
    private readonly ILocationChallengeParticipationRepository _locationChallengeParticipationRepository;
    private readonly ISocialChallengeExecutionRepository _socialChallengeExecutionRepository;
    private readonly IThematicChallengeParticipationRepository _thematicChallengeParticipationRepository;
    private readonly ExperienceRecord _experienceRecord;
    private readonly GoalSetting _goalSetting;
    private readonly IUnitOfWork _unitOfWork;

    public PersonalGoalsService(
        IPersonalGoalRepository personalGoalRepository,
        IQuizParticipationRepository quizParticipationRepository,
        ILocationChallengeParticipationRepository locationChallengeParticipationRepository,
        ISocialChallengeExecutionRepository socialChallengeExecutionRepository,
        IThematicChallengeParticipationRepository thematicChallengeParticipationRepository,
        ExperienceRecord experienceRecord,
        GoalSetting goalSetting,
        IUnitOfWork unitOfWork)
    {
        _personalGoalRepository = personalGoalRepository;
        _quizParticipationRepository = quizParticipationRepository;
        _locationChallengeParticipationRepository = locationChallengeParticipationRepository;
        _socialChallengeExecutionRepository = socialChallengeExecutionRepository;
        _thematicChallengeParticipationRepository = thematicChallengeParticipationRepository;
        _experienceRecord = experienceRecord;
        _goalSetting = goalSetting;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> CreateGoalAsync(Guid explorerId, CreateGoalDto dto)
    {
        var goals = await _personalGoalRepository.GetByExplorerAsync(explorerId);
        var gains = await LoadGainsAsync(explorerId);

        var goal = _goalSetting.Set(explorerId, dto.Type, dto.ChallengeType, dto.TargetValue, dto.Deadline,
            goals, gains, DateTime.UtcNow);

        _personalGoalRepository.Add(goal);
        await _unitOfWork.SaveChangesAsync();
        return goal.Id;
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
