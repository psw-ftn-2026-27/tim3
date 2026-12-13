namespace Games.Application.SocialChallengeExecutions;

public interface ISocialChallengeExecutionReadRepository
{
    Task<int> GetExperienceSumAsync(Guid explorerId);
}
