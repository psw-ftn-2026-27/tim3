using Games.Application.SocialChallenges;
using Games.Domain.Chains;
using Games.Domain.SocialChallenges;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.SocialChallenges;

internal sealed class SocialChallengeRepository : ISocialChallengeRepository
{
    private readonly GamesDbContext _dbContext;

    public SocialChallengeRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<SocialChallenge?> GetByIdAsync(Guid id)
    {
        return _dbContext.SocialChallenges.FirstOrDefaultAsync(socialChallenge => socialChallenge.Id == id);
    }

    public Task<List<SocialChallenge>> GetByThematicChallengeAsync(Guid thematicChallengeId)
    {
        return _dbContext.SocialChallenges
            .Where(socialChallenge => socialChallenge.ChainMembership!.Kind == ChainKind.ThematicChallenge
                && socialChallenge.ChainMembership.ChainId == thematicChallengeId)
            .ToListAsync();
    }

    public Task<List<SocialChallenge>> GetByCompetitionAsync(Guid competitionId)
    {
        return _dbContext.SocialChallenges
            .Where(socialChallenge => socialChallenge.ChainMembership!.Kind == ChainKind.Competition
                && socialChallenge.ChainMembership.ChainId == competitionId)
            .ToListAsync();
    }

    public void Add(SocialChallenge socialChallenge)
    {
        _dbContext.SocialChallenges.Add(socialChallenge);
    }

    public void Remove(SocialChallenge socialChallenge)
    {
        _dbContext.SocialChallenges.Remove(socialChallenge);
    }
}
