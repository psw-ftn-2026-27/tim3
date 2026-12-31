using Games.Application.ExplorerExperiences;
using Games.Domain.ExplorerExperiences;
using Shared.Domain;

namespace Games.Application.ExperienceProgress;

public sealed class ExperienceProgressQueries
{
    private readonly ExperienceGainsLoader _experienceGainsLoader;
    private readonly IExplorerExperienceReadRepository _explorerExperienceReadRepository;
    private readonly EarlierExperienceSum _earlierExperienceSum;
    private readonly ExperienceRecord _experienceRecord;

    public ExperienceProgressQueries(
        ExperienceGainsLoader experienceGainsLoader,
        IExplorerExperienceReadRepository explorerExperienceReadRepository,
        EarlierExperienceSum earlierExperienceSum,
        ExperienceRecord experienceRecord)
    {
        _experienceGainsLoader = experienceGainsLoader;
        _explorerExperienceReadRepository = explorerExperienceReadRepository;
        _earlierExperienceSum = earlierExperienceSum;
        _experienceRecord = experienceRecord;
    }

    public async Task<ExperienceProgressDto> GetProgressAsync(Guid explorerId)
    {
        var savedTotal = await _explorerExperienceReadRepository.GetTotalAsync(explorerId);
        var totalExperience = savedTotal ?? await _earlierExperienceSum.CalculateAsync(explorerId);
        var currentTitle = Title.For(totalExperience);
        var nextTitle = Title.NextAfter(currentTitle);
        var titleHistory = _experienceRecord.TitleHistory(await _experienceGainsLoader.LoadAsync(explorerId));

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

        var experienceHistory = _experienceRecord.ExperienceHistory(await _experienceGainsLoader.LoadAsync(explorerId));
        var items = experienceHistory
            .OrderByDescending(gain => gain.GainedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(gain => new ExperienceGainDto(gain.Source, gain.Experience, gain.GainedAt, gain.LobbyId))
            .ToList();

        return new PageResult<ExperienceGainDto>(items, experienceHistory.Count);
    }
}
