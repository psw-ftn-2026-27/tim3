using Games.Domain.SocialChallengeExecutions;

namespace Games.Application.SocialChallengeExecutions;

public interface ISocialChallengeExecutionRepository
{
    Task<SocialChallengeExecution?> GetActiveAsync(Guid challengeId, Guid? teamId);
    Task<List<SocialChallengeExecution>> GetActiveInThematicChallengesAsync();
    Task<SocialChallengeExecution?> GetLatestForExplorerAsync(Guid challengeId, Guid explorerId);
    Task<SocialChallengeExecution?> GetLatestOfTeamAsync(Guid challengeId, Guid? teamId);
    Task<List<SocialChallengeExecution>> GetByExplorerAsync(Guid explorerId);
    Task<List<Guid>> GetRewardedExplorerIdsAsync(Guid challengeId, DateTime from, DateTime to);
    void Add(SocialChallengeExecution execution);
}
