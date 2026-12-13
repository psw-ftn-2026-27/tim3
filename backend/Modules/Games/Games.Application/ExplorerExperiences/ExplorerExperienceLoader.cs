using Games.Domain.ExplorerExperiences;

namespace Games.Application.ExplorerExperiences;

// The quiz, location challenge and social challenge services all award XP, and an explorer may gain XP
// before the total is ever kept, so they share this class to load the total or start it.
public sealed class ExplorerExperienceLoader
{
    private readonly IExplorerExperienceRepository _explorerExperienceRepository;
    private readonly EarlierExperienceSum _earlierExperienceSum;

    public ExplorerExperienceLoader(
        IExplorerExperienceRepository explorerExperienceRepository,
        EarlierExperienceSum earlierExperienceSum)
    {
        _explorerExperienceRepository = explorerExperienceRepository;
        _earlierExperienceSum = earlierExperienceSum;
    }

    // P6: a total that is not kept yet starts with the XP of the participations already in the database,
    // read before the command saves its new reward.
    public async Task<ExplorerExperience> LoadAsync(Guid explorerId)
    {
        var explorerExperience = await _explorerExperienceRepository.GetAsync(explorerId);
        if (explorerExperience is not null)
        {
            return explorerExperience;
        }

        explorerExperience = new ExplorerExperience(explorerId, await _earlierExperienceSum.CalculateAsync(explorerId));
        _explorerExperienceRepository.Add(explorerExperience);
        return explorerExperience;
    }
}
