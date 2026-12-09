using Games.Application.SocialChallengeAuthoring;
using Games.Application.SocialChallengePlaying;
using Games.Application.SocialChallenges;
using Games.Application.ThematicChallengeAuthoring;
using Games.Application.ThematicChallenges;
using Games.Domain.SocialChallengeExecutions;
using Games.Domain.SocialChallenges;
using Microsoft.EntityFrameworkCore;
using Shared.Domain;

namespace Games.Infrastructure.Persistence.SocialChallenges;

internal sealed class SocialChallengeReadRepository : ISocialChallengeReadRepository
{
    private readonly GamesDbContext _dbContext;

    public SocialChallengeReadRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PageResult<SocialChallengeDto>> GetPageAsync(int page, int pageSize)
    {
        var socialChallenges = _dbContext.SocialChallenges
            .Where(socialChallenge => socialChallenge.ThematicChallengeId == null)
            .OrderBy(socialChallenge => socialChallenge.Name)
            .ThenBy(socialChallenge => socialChallenge.Id);

        var totalCount = await socialChallenges.CountAsync();
        var items = await ProjectToDtos(socialChallenges)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PageResult<SocialChallengeDto>(items, totalCount);
    }

    public Task<SocialChallengeDto?> GetByIdAsync(Guid id)
    {
        return ProjectToDtos(_dbContext.SocialChallenges.Where(socialChallenge => socialChallenge.Id == id))
            .FirstOrDefaultAsync();
    }

    // P8 of thematic challenge solving: a challenge from a chain is listed while its execution runs, so anyone can join it.
    public async Task<PageResult<PublishedSocialChallengeDto>> GetPublishedAsync(Guid explorerId, int page, int pageSize)
    {
        var socialChallenges = _dbContext.SocialChallenges
            .Where(socialChallenge => socialChallenge.Status == SocialChallengeStatus.Published
                && socialChallenge.Location != null
                && (socialChallenge.ThematicChallengeId == null
                    || _dbContext.SocialChallengeExecutions.Any(execution => execution.ChallengeId == socialChallenge.Id
                        && execution.Status == SocialChallengeExecutionStatus.Active)))
            .OrderBy(socialChallenge => socialChallenge.Name)
            .ThenBy(socialChallenge => socialChallenge.Id);

        var totalCount = await socialChallenges.CountAsync();
        var items = await socialChallenges
            .Select(socialChallenge => new PublishedSocialChallengeDto(
                socialChallenge.Id,
                socialChallenge.Name,
                socialChallenge.ActivePeriod.Start,
                socialChallenge.ActivePeriod.End,
                socialChallenge.Gathering.PeopleRequired,
                socialChallenge.Location!.Latitude,
                socialChallenge.Location.Longitude,
                _dbContext.SocialChallengeExecutions.Count(execution =>
                    execution.ChallengeId == socialChallenge.Id
                    && execution.Status == SocialChallengeExecutionStatus.Solved
                    && execution.Participants.Any(participant => participant.ExplorerId == explorerId))))
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PageResult<PublishedSocialChallengeDto>(items, totalCount);
    }

    public Task<List<ChainChallengeDto>> GetByThematicChallengeAsync(Guid thematicChallengeId)
    {
        return _dbContext.SocialChallenges
            .Where(socialChallenge => socialChallenge.ThematicChallengeId == thematicChallengeId)
            .OrderBy(socialChallenge => socialChallenge.Name)
            .ThenBy(socialChallenge => socialChallenge.Id)
            .Select(socialChallenge => new ChainChallengeDto(socialChallenge.Id, ChainChallengeType.SocialChallenge,
                socialChallenge.Name, socialChallenge.Completion.ExperienceGained))
            .ToListAsync();
    }

    private static IQueryable<SocialChallengeDto> ProjectToDtos(IQueryable<SocialChallenge> socialChallenges)
    {
        return socialChallenges
            .Select(socialChallenge => new SocialChallengeDto(
                socialChallenge.Id,
                socialChallenge.Name,
                socialChallenge.Status,
                socialChallenge.ActivePeriod.Start,
                socialChallenge.ActivePeriod.End,
                socialChallenge.Gathering.PeopleRequired,
                socialChallenge.Gathering.Radius,
                socialChallenge.Completion.ExperienceGained,
                socialChallenge.Completion.EndMessage,
                socialChallenge.Location == null ? null : socialChallenge.Location.Latitude,
                socialChallenge.Location == null ? null : socialChallenge.Location.Longitude,
                socialChallenge.ThematicChallengeId));
    }
}
