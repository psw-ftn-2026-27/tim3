using Games.Application.ExplorerExperiences;
using Games.Application.LocationChallengeParticipations;
using Games.Application.QuizParticipations;
using Games.Application.SocialChallengeExecutions;
using Games.Application.ThematicChallengeParticipations;
using Games.Domain.ExplorerExperiences;
using Shared.Domain;

namespace Games.Application.ExperienceProgress;

public sealed class ExperienceProgressQueries
{
    private readonly IExplorerExperienceReadRepository _explorerExperienceReadRepository;
    private readonly EarlierExperienceSum _earlierExperienceSum;
    private readonly IQuizParticipationRepository _quizParticipationRepository;
    private readonly ILocationChallengeParticipationRepository _locationChallengeParticipationRepository;
    private readonly ISocialChallengeExecutionRepository _socialChallengeExecutionRepository;
    private readonly IThematicChallengeParticipationRepository _thematicChallengeParticipationRepository;
    private readonly ExperienceRecord _experienceRecord;

    public ExperienceProgressQueries(
        IExplorerExperienceReadRepository explorerExperienceReadRepository,
        EarlierExperienceSum earlierExperienceSum,
        IQuizParticipationRepository quizParticipationRepository,
        ILocationChallengeParticipationRepository locationChallengeParticipationRepository,
        ISocialChallengeExecutionRepository socialChallengeExecutionRepository,
        IThematicChallengeParticipationRepository thematicChallengeParticipationRepository,
        ExperienceRecord experienceRecord)
    {
        _explorerExperienceReadRepository = explorerExperienceReadRepository;
        _earlierExperienceSum = earlierExperienceSum;
        _quizParticipationRepository = quizParticipationRepository;
        _locationChallengeParticipationRepository = locationChallengeParticipationRepository;
        _socialChallengeExecutionRepository = socialChallengeExecutionRepository;
        _thematicChallengeParticipationRepository = thematicChallengeParticipationRepository;
        _experienceRecord = experienceRecord;
    }

    public async Task<ExperienceProgressDto> GetProgressAsync(Guid explorerId)
    {
        var savedTotal = await _explorerExperienceReadRepository.GetTotalAsync(explorerId);
        var totalExperience = savedTotal ?? await _earlierExperienceSum.CalculateAsync(explorerId);
        var currentTitle = Title.For(totalExperience);
        var nextTitle = Title.NextAfter(currentTitle);
        var titleHistory = _experienceRecord.TitleHistory(await LoadGainsAsync(explorerId));

        return new ExperienceProgressDto(
            totalExperience,
            new TitleDto(currentTitle.Name, currentTitle.RequiredExperience),
            nextTitle is null ? null : new TitleDto(nextTitle.Name, nextTitle.RequiredExperience),
            nextTitle is null ? null : nextTitle.RequiredExperience - totalExperience,
            titleHistory
                .Select(reached => new ReachedTitleDto(reached.Title.Name, reached.Title.RequiredExperience, reached.ReachedAt))
                .ToList());
    }

    public async Task<PageResult<ExperienceGainDto>> GetExperienceHistoryAsync(Guid explorerId, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var experienceHistory = _experienceRecord.ExperienceHistory(await LoadGainsAsync(explorerId));
        var items = experienceHistory
            .OrderByDescending(gain => gain.GainedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(gain => new ExperienceGainDto(gain.Source, gain.Experience, gain.GainedAt))
            .ToList();

        return new PageResult<ExperienceGainDto>(items, experienceHistory.Count);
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
