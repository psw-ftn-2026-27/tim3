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

    public async Task<PageResult<ThematicChallengeSummaryDto>> GetPageAsync(ThematicChallengeKind? kind, int page, int pageSize)
    {
        var thematicChallenges = ThematicChallengesOfKind(kind)
            .OrderBy(thematicChallenge => thematicChallenge.Name)
            .ThenBy(thematicChallenge => thematicChallenge.Id);

        var totalCount = await thematicChallenges.CountAsync();
        var items = await ProjectToSummaries(thematicChallenges.Skip((page - 1) * pageSize).Take(pageSize))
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

    // The kind is not stored, so the filter and the projection both ask Place which kind a place gives.
    private IQueryable<ThematicChallenge> ThematicChallengesOfKind(ThematicChallengeKind? kind)
    {
        if (kind is null)
        {
            return _dbContext.ThematicChallenges;
        }

        var placeKind = Place.PlaceKindFor(kind.Value);
        return _dbContext.ThematicChallenges.Where(thematicChallenge => thematicChallenge.Place.Kind == placeKind);
    }

    private static IQueryable<ThematicChallengeSummaryDto> ProjectToSummaries(IQueryable<ThematicChallenge> thematicChallenges)
    {
        return thematicChallenges.Select(thematicChallenge => new ThematicChallengeSummaryDto(
            thematicChallenge.Id,
            thematicChallenge.Name,
            Place.ChallengeKindFor(thematicChallenge.Place.Kind),
            thematicChallenge.Place.Kind,
            thematicChallenge.Place.Name,
            thematicChallenge.Status));
    }
}
