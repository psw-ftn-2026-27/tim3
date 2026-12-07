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

    // The kind is not stored, so the filter and the projection both ask Place which kind a place gives.
    public async Task<PageResult<ThematicChallengeSummaryDto>> GetPageAsync(ThematicChallengeKind? kind, int page, int pageSize)
    {
        IQueryable<ThematicChallenge> thematicChallenges = _dbContext.ThematicChallenges;
        if (kind is not null)
        {
            var placeKind = Place.PlaceKindFor(kind.Value);
            thematicChallenges = thematicChallenges.Where(thematicChallenge => thematicChallenge.Place.Kind == placeKind);
        }
        thematicChallenges = thematicChallenges
            .OrderBy(thematicChallenge => thematicChallenge.Name)
            .ThenBy(thematicChallenge => thematicChallenge.Id);

        var totalCount = await thematicChallenges.CountAsync();
        var items = await thematicChallenges
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(thematicChallenge => new ThematicChallengeSummaryDto(
                thematicChallenge.Id,
                thematicChallenge.Name,
                Place.ChallengeKindFor(thematicChallenge.Place.Kind),
                thematicChallenge.Place.Kind,
                thematicChallenge.Place.Name,
                thematicChallenge.Status))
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
}
