using Games.Application.ThematicChallengeAuthoring;
using Games.Application.ThematicChallenges;
using Games.Domain.ThematicChallenges;
using Microsoft.EntityFrameworkCore;
using Shared.Domain;

namespace Games.Infrastructure.Persistence.ThematicChallenges;

internal sealed class ThematicChallengeReadRepository : IThematicChallengeReadRepository
{
    private readonly GamesDbContext _dbContext;

    public ThematicChallengeReadRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PageResult<ThematicChallengeSummaryDto>> GetPageAsync(ThematicChallengeKind? kind, int page, int pageSize, DateTime now)
    {
        var thematicChallenges = ThematicChallengesOfKind(kind)
            .OrderBy(thematicChallenge => thematicChallenge.Name)
            .ThenBy(thematicChallenge => thematicChallenge.Id);

        var totalCount = await thematicChallenges.CountAsync();
        var items = await ProjectToSummaries(thematicChallenges.Skip((page - 1) * pageSize).Take(pageSize), now)
            .ToListAsync();

        return new PageResult<ThematicChallengeSummaryDto>(items, totalCount);
    }

    // The chain is left empty here; ThematicChallengeAuthoringQueries completes it from the
    // read repositories of the chained challenges.
    public Task<ThematicChallengeDto?> GetByIdAsync(Guid id)
    {
        return _dbContext.ThematicChallenges
            .Where(thematicChallenge => thematicChallenge.Id == id)
            .Select(thematicChallenge => new ThematicChallengeDto(
                thematicChallenge.Id,
                thematicChallenge.Name,
                thematicChallenge.Description,
                Place.ChallengeKindFor(thematicChallenge.Place.Kind),
                thematicChallenge.Place.Kind,
                thematicChallenge.Place.Name,
                thematicChallenge.ExperienceGained,
                thematicChallenge.Image,
                thematicChallenge.Status,
                new List<ChainChallengeDto>()))
            .FirstOrDefaultAsync();
    }

    // Two thematic challenges of the same kind are never current at once, so only the last published one can be.
    // Whether it has expired is asked of the same rule ThematicChallenge uses.
    public async Task<CurrentThematicChallengeDto?> GetCurrentAsync(ThematicChallengeKind kind, DateTime now)
    {
        var lastPublished = await ThematicChallengesOfKind(kind)
            .Where(thematicChallenge => thematicChallenge.PublishedAt != null)
            .OrderByDescending(thematicChallenge => thematicChallenge.PublishedAt)
            .Select(thematicChallenge => new
            {
                Current = new CurrentThematicChallengeDto(thematicChallenge.Id, thematicChallenge.Name, thematicChallenge.Image),
                Expired = ThematicChallenge.IsExpiredFor(kind, thematicChallenge.PublishedAt, now)
            })
            .FirstOrDefaultAsync();

        if (lastPublished is null || lastPublished.Expired)
        {
            return null;
        }
        return lastPublished.Current;
    }

    // The kind is not stored, so the filter and the projection both ask Place which kind a place gives;
    // the deadline and expiry likewise ask ThematicChallenge.
    private IQueryable<ThematicChallenge> ThematicChallengesOfKind(ThematicChallengeKind? kind)
    {
        if (kind is null)
        {
            return _dbContext.ThematicChallenges;
        }

        var placeKind = Place.PlaceKindFor(kind.Value);
        return _dbContext.ThematicChallenges.Where(thematicChallenge => thematicChallenge.Place.Kind == placeKind);
    }

    private static IQueryable<ThematicChallengeSummaryDto> ProjectToSummaries(IQueryable<ThematicChallenge> thematicChallenges,
        DateTime now)
    {
        return thematicChallenges.Select(thematicChallenge => new ThematicChallengeSummaryDto(
            thematicChallenge.Id,
            thematicChallenge.Name,
            Place.ChallengeKindFor(thematicChallenge.Place.Kind),
            thematicChallenge.Place.Kind,
            thematicChallenge.Place.Name,
            thematicChallenge.Status,
            thematicChallenge.PublishedAt,
            ThematicChallenge.DeadlineFor(Place.ChallengeKindFor(thematicChallenge.Place.Kind), thematicChallenge.PublishedAt),
            ThematicChallenge.IsExpiredFor(Place.ChallengeKindFor(thematicChallenge.Place.Kind), thematicChallenge.PublishedAt, now)));
    }
}
