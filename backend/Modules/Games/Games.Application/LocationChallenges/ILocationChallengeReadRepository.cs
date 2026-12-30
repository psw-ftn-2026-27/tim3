using Games.Application.CompetitionAuthoring;
using Games.Application.ConquestChallengeAuthoring;
using Games.Application.LocationChallengeAuthoring;
using Games.Application.ThematicChallengeAuthoring;
using Shared.Domain;

namespace Games.Application.LocationChallenges;

public interface ILocationChallengeReadRepository
{
    Task<PageResult<LocationChallengeSummaryDto>> GetPageAsync(int page, int pageSize);
    Task<LocationChallengeDto?> GetByIdAsync(Guid id);
    Task<List<ChainChallengeDto>> GetByThematicChallengeAsync(Guid thematicChallengeId);
    Task<List<CompetitionChallengeDto>> GetByCompetitionAsync(Guid competitionId);
    Task<LocatedLocationChallengeDto?> GetLocatedAsync(Guid id);
    Task<List<LocatedLocationChallengeDto>> GetForConquestAsync();
}
