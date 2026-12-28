using Games.Application.CompetitionAuthoring;
using Shared.Domain;

namespace Games.Application.Competitions;

public interface ICompetitionReadRepository
{
    Task<PageResult<CompetitionSummaryDto>> GetPageAsync(int page, int pageSize);
    Task<CompetitionDto?> GetByIdAsync(Guid id);
}
