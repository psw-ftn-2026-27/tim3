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
}
