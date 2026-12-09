namespace Games.Application.ExplorerExperiences;

public interface IExplorerExperienceReadRepository
{
    Task<int?> GetTotalAsync(Guid explorerId);
}
