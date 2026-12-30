using Games.Application.CompetitionAuthoring;
using Games.Application.CompetitionLobbyGathering;
using Shared.Domain;

namespace Games.Application.Competitions;

public interface ICompetitionReadRepository
{
    Task<PageResult<CompetitionSummaryDto>> GetPageAsync(int page, int pageSize);
    Task<PageResult<ActiveCompetitionDto>> GetActivePageAsync(IReadOnlyCollection<Guid> competitionIdsWithOpenLobby, int page, int pageSize);
    Task<CompetitionDto?> GetByIdAsync(Guid id);
}
