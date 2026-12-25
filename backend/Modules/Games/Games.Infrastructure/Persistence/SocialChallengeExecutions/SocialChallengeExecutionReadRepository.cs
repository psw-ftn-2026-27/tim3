using Games.Application.SocialChallengeExecutions;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.SocialChallengeExecutions;

internal sealed class SocialChallengeExecutionReadRepository : ISocialChallengeExecutionReadRepository
{
    private readonly GamesDbContext _dbContext;

    public SocialChallengeExecutionReadRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<int> GetExperienceSumAsync(Guid explorerId)
    {
        return _dbContext.SocialChallengeExecutions
            .SelectMany(execution => execution.Participants)
            .Where(participant => participant.ExplorerId == explorerId)
            .SumAsync(participant => participant.ExperienceGained ?? 0);
    }

    // A social challenge is solved for all its participants at once, so each of them counts.
    public Task<Dictionary<DateOnly, int>> CountSolvedByDayAsync(DateOnly from, DateOnly to)
    {
        return _dbContext.SocialChallengeExecutions
            .Where(execution => execution.SolvedAt != null
                && DateOnly.FromDateTime(execution.SolvedAt!.Value) >= from
                && DateOnly.FromDateTime(execution.SolvedAt!.Value) <= to)
            .SelectMany(execution => execution.Participants, (execution, _) => DateOnly.FromDateTime(execution.SolvedAt!.Value))
            .GroupBy(date => date)
            .Select(day => new { Date = day.Key, Count = day.Count() })
            .ToDictionaryAsync(day => day.Date, day => day.Count);
    }
}
