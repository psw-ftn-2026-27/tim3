using Games.Application.ThematicChallengeAuthoring;
using Games.Domain.ThematicChallenges;
using Shared.Domain;

namespace Games.Application.ThematicChallenges;

public interface IThematicChallengeReadRepository
{
    Task<PageResult<ThematicChallengeSummaryDto>> GetPageAsync(ThematicChallengeKind? kind, int page, int pageSize, DateTime now);
    Task<ThematicChallengeDto?> GetByIdAsync(Guid id);
    Task<CurrentThematicChallengeDto?> GetCurrentAsync(ThematicChallengeKind kind, DateTime now);
}
