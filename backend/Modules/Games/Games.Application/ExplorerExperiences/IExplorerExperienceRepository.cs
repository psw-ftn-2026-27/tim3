using Games.Domain.ExplorerExperiences;

namespace Games.Application.ExplorerExperiences;

public interface IExplorerExperienceRepository
{
    Task<ExplorerExperience?> GetAsync(Guid explorerId);
    void Add(ExplorerExperience explorerExperience);
}
