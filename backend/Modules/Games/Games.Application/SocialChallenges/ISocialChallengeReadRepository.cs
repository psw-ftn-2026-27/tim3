using Games.Application.CompetitionAuthoring;
using Games.Application.SocialChallengeAuthoring;
using Games.Application.SocialChallengePlaying;
using Games.Application.ThematicChallengeAuthoring;
using Shared.Domain;

namespace Games.Application.SocialChallenges;

public interface ISocialChallengeReadRepository
{
    Task<PageResult<SocialChallengeDto>> GetPageAsync(int page, int pageSize);
    Task<SocialChallengeDto?> GetByIdAsync(Guid id);
    Task<PageResult<PublishedSocialChallengeDto>> GetPublishedAsync(Guid explorerId, IReadOnlyCollection<Guid> runningChainChallengeIds,
        int page, int pageSize);
    Task<List<ChainChallengeDto>> GetByThematicChallengeAsync(Guid thematicChallengeId);
    Task<List<CompetitionChallengeDto>> GetByCompetitionAsync(Guid competitionId);
}
