using Games.Application.ExplorerExperiences;
using Games.Domain.ExplorerExperiences;
using Games.Domain.PersonalGoals;
using Shared.Domain.Exceptions;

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

    public async Task EditGoalAsync(Guid explorerId, Guid personalGoalId, EditGoalDto dto)
    {
        var goal = await GetGoalAsync(explorerId, personalGoalId);
        var gains = await _experienceGainsLoader.LoadAsync(explorerId);

        goal.Edit(dto.TargetValue, dto.Deadline, gains, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task DeleteGoalAsync(Guid explorerId, Guid personalGoalId)
    {
        var goal = await GetGoalAsync(explorerId, personalGoalId);
        var gains = await _experienceGainsLoader.LoadAsync(explorerId);

        goal.EnsureCanBeDeleted(gains, DateTime.UtcNow);
        _personalGoalRepository.Remove(goal);
        await _unitOfWork.SaveChangesAsync();
    }

    // P7: another explorer's goal is not found.
    private async Task<PersonalGoal> GetGoalAsync(Guid explorerId, Guid personalGoalId)
    {
        var goal = await _personalGoalRepository.GetAsync(explorerId, personalGoalId);
        if (goal is null)
        {
            throw new NotFoundException($"Personal goal {personalGoalId} does not exist.");
        }
        return goal;
    }
}
