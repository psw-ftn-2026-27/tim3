using Games.Application.ThematicChallenges;
using Games.Domain.ThematicChallenges;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.ThematicChallenges;

internal sealed class ThematicChallengeRepository : IThematicChallengeRepository
{
    private readonly GamesDbContext _dbContext;

    public ThematicChallengeRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<ThematicChallenge?> GetByIdAsync(Guid id)
    {
        return _dbContext.ThematicChallenges.FirstOrDefaultAsync(thematicChallenge => thematicChallenge.Id == id);
    }

    public Task<ThematicChallenge?> GetLastPublishedAsync(ThematicChallengeKind kind)
    {
        var placeKind = Place.PlaceKindFor(kind);
        return _dbContext.ThematicChallenges
            .Where(thematicChallenge => thematicChallenge.PublishedAt != null && thematicChallenge.Place.Kind == placeKind)
            .OrderByDescending(thematicChallenge => thematicChallenge.PublishedAt)
            .FirstOrDefaultAsync();
    }

    public void Add(ThematicChallenge thematicChallenge)
    {
        _dbContext.ThematicChallenges.Add(thematicChallenge);
    }

    public void Remove(ThematicChallenge thematicChallenge)
    {
        _dbContext.ThematicChallenges.Remove(thematicChallenge);
    }
}
