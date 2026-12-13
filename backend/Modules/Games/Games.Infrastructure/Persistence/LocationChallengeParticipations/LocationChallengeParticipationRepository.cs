using Games.Application.LocationChallengeParticipations;
using Games.Domain.LocationChallenges;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.LocationChallengeParticipations;

internal sealed class LocationChallengeParticipationRepository : ILocationChallengeParticipationRepository
{
    private readonly GamesDbContext _dbContext;

    public LocationChallengeParticipationRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<List<LocationChallengeParticipation>> GetByExplorerAsync(Guid explorerId)
    {
        return _dbContext.LocationChallengeParticipations
            .Where(participation => participation.ExplorerId == explorerId)
            .ToListAsync();
    }

    // The explorer's participations in the location challenges of one thematic challenge, or, for null,
    // in the location challenges outside every chain.
    public Task<List<LocationChallengeParticipation>> GetByExplorerInThematicChallengeAsync(Guid explorerId,
        Guid? thematicChallengeId)
    {
        return _dbContext.LocationChallengeParticipations
            .Where(participation => participation.ExplorerId == explorerId
                && _dbContext.LocationChallenges.Any(locationChallenge =>
                    locationChallenge.Id == participation.LocationChallengeId
                    && locationChallenge.ThematicChallengeId == thematicChallengeId))
            .ToListAsync();
    }

    public Task<LocationChallengeParticipation?> GetAsync(Guid explorerId, Guid locationChallengeId)
    {
        return _dbContext.LocationChallengeParticipations.FirstOrDefaultAsync(participation =>
            participation.ExplorerId == explorerId && participation.LocationChallengeId == locationChallengeId);
    }

    public void Add(LocationChallengeParticipation participation)
    {
        _dbContext.LocationChallengeParticipations.Add(participation);
    }
}
