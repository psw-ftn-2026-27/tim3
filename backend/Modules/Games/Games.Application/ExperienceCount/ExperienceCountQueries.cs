using Games.Application.ExplorerExperiences;

namespace Games.Application.ExperienceCount;

public sealed class ExperienceCountQueries
{
    private readonly IExplorerExperienceReadRepository _explorerExperienceReadRepository;
    private readonly EarlierExperienceSum _earlierExperienceSum;

    public ExperienceCountQueries(
        IExplorerExperienceReadRepository explorerExperienceReadRepository,
        EarlierExperienceSum earlierExperienceSum)
    {
        _explorerExperienceReadRepository = explorerExperienceReadRepository;
        _earlierExperienceSum = earlierExperienceSum;
    }

    // Before the first reward the total is not kept yet, so it is the sum of the participations (P6), or 0 (P2).
    public async Task<TotalExperienceDto> GetTotalAsync(Guid explorerId)
    {
        var savedTotal = await _explorerExperienceReadRepository.GetTotalAsync(explorerId);
        return new TotalExperienceDto(savedTotal ?? await _earlierExperienceSum.CalculateAsync(explorerId));
    }
}
