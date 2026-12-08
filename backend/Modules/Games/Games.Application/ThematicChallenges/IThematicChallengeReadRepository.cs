using Games.Application.ThematicChallengeAuthoring;
using Games.Domain.ThematicChallenges;
using Shared.Domain;

namespace Games.Application.ThematicChallenges;

public interface IThematicChallengeReadRepository
{
    Task<PageResult<ThematicChallengeSummaryDto>> GetPageAsync(ThematicChallengeKind? kind, int page, int pageSize);
    Task<ThematicChallengeDto?> GetByIdAsync(Guid id);
}
