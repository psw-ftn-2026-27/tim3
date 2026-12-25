namespace Games.Application.SocialChallengeExecutions;

public interface ISocialChallengeExecutionReadRepository
{
    Task<int> GetExperienceSumAsync(Guid explorerId);
    Task<Dictionary<DateOnly, int>> CountSolvedByDayAsync(DateOnly from, DateOnly to);
}
