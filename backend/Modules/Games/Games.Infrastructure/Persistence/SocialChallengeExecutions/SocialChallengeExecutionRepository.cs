using Games.Application.SocialChallengeExecutions;
using Games.Domain.Chains;
using Games.Domain.SocialChallengeExecutions;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.SocialChallengeExecutions;

internal sealed class SocialChallengeExecutionRepository : ISocialChallengeExecutionRepository
{
    private readonly GamesDbContext _dbContext;

    public SocialChallengeExecutionRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // The active execution of one team in a race, or, for null, the one outside races.
    public Task<SocialChallengeExecution?> GetActiveAsync(Guid challengeId, Guid? teamId)
    {
        return _dbContext.SocialChallengeExecutions
            .Where(execution => execution.ChallengeId == challengeId
                && execution.TeamId == teamId
                && execution.Status == SocialChallengeExecutionStatus.Active)
            .OrderByDescending(execution => execution.StartedAt)
            .FirstOrDefaultAsync();
    }

    // The executions still marked active of every social challenge from a thematic challenge's chain.
    public Task<List<SocialChallengeExecution>> GetActiveInThematicChallengesAsync()
    {
        return _dbContext.SocialChallengeExecutions
            .Where(execution => execution.Status == SocialChallengeExecutionStatus.Active
                && _dbContext.SocialChallenges.Any(socialChallenge => socialChallenge.Id == execution.ChallengeId
                    && socialChallenge.ChainMembership!.Kind == ChainKind.ThematicChallenge))
            .ToListAsync();
    }

    public Task<SocialChallengeExecution?> GetLatestForExplorerAsync(Guid challengeId, Guid explorerId)
    {
        return _dbContext.SocialChallengeExecutions
            .Where(execution => execution.ChallengeId == challengeId
                && execution.Participants.Any(participant => participant.ExplorerId == explorerId))
            .OrderByDescending(execution => execution.StartedAt)
            .FirstOrDefaultAsync();
    }

    public Task<SocialChallengeExecution?> GetLatestOfTeamAsync(Guid challengeId, Guid? teamId)
    {
        return _dbContext.SocialChallengeExecutions
            .Where(execution => execution.ChallengeId == challengeId && execution.TeamId == teamId)
            .OrderByDescending(execution => execution.StartedAt)
            .FirstOrDefaultAsync();
    }

    public Task<List<SocialChallengeExecution>> GetByExplorerAsync(Guid explorerId)
    {
        return _dbContext.SocialChallengeExecutions
            .Where(execution => execution.Participants.Any(participant => participant.ExplorerId == explorerId))
            .ToListAsync();
    }

    public Task<List<Guid>> GetRewardedExplorerIdsAsync(Guid challengeId, DateTime from, DateTime to)
    {
        return _dbContext.SocialChallengeExecutions
            .Where(execution => execution.ChallengeId == challengeId
                && execution.Status == SocialChallengeExecutionStatus.Solved
                && execution.SolvedAt >= from
                && execution.SolvedAt < to)
            .SelectMany(execution => execution.Participants)
            .Where(participant => participant.ExperienceGained > 0)
            .Select(participant => participant.ExplorerId)
            .Distinct()
            .ToListAsync();
    }

    public void Add(SocialChallengeExecution execution)
    {
        _dbContext.SocialChallengeExecutions.Add(execution);
    }
}
