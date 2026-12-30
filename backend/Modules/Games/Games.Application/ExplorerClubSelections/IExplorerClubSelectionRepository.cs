using Games.Domain.ExplorerClubSelections;

namespace Games.Application.ExplorerClubSelections;

public interface IExplorerClubSelectionRepository
{
    Task<ExplorerClubSelection?> GetByExplorerAsync(Guid explorerId);
    void Add(ExplorerClubSelection explorerClubSelection);
}
