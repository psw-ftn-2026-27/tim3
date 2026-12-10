using Games.Application.ExplorerExperiences;
using Games.Domain.ExplorerExperiences;
using Games.Domain.PersonalGoals;

namespace Games.Application.PersonalGoals;

public sealed class PersonalGoalsService
{
    private readonly ExperienceGainsLoader _experienceGainsLoader;
    private readonly IPersonalGoalRepository _personalGoalRepository;
    private readonly GoalSetting _goalSetting;
    private readonly IUnitOfWork _unitOfWork;

    public PersonalGoalsService(
        ExperienceGainsLoader experienceGainsLoader,
        IPersonalGoalRepository personalGoalRepository,
        GoalSetting goalSetting,
        IUnitOfWork unitOfWork)
    {
        _experienceGainsLoader = experienceGainsLoader;
        _personalGoalRepository = personalGoalRepository;
        _goalSetting = goalSetting;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> CreateGoalAsync(Guid explorerId, CreateGoalDto dto)
    {
        var goals = await _personalGoalRepository.GetByExplorerAsync(explorerId);
        var gains = await _experienceGainsLoader.LoadAsync(explorerId);
        var now = DateTime.UtcNow;

        _goalSetting.EnsureCanSet(goals, gains, now);
        var goal = new PersonalGoal(explorerId, dto.Type, dto.ChallengeType, dto.TargetValue, dto.Deadline, now);

        _personalGoalRepository.Add(goal);
        await _unitOfWork.SaveChangesAsync();
        return goal.Id;
    }
}
