using Games.Application.LocationChallengeParticipations;
using Games.Domain.Chains;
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
        var locationChallenges = thematicChallengeId is null
            ? _dbContext.LocationChallenges.Where(locationChallenge => locationChallenge.ChainMembership == null)
            : _dbContext.LocationChallenges.Where(locationChallenge =>
                locationChallenge.ChainMembership!.Kind == ChainKind.ThematicChallenge
                && locationChallenge.ChainMembership.ChainId == thematicChallengeId);

        return _dbContext.LocationChallengeParticipations
            .Where(participation => participation.ExplorerId == explorerId
                && locationChallenges.Any(locationChallenge => locationChallenge.Id == participation.LocationChallengeId))
            .ToListAsync();
    }

    public Task<List<LocationChallengeParticipation>> GetByExplorerInLobbyAsync(Guid explorerId, Guid lobbyId)
    {
        return _dbContext.LocationChallengeParticipations
            .Where(participation => participation.ExplorerId == explorerId && participation.LobbyId == lobbyId)
            .ToListAsync();
    }

    public Task<LocationChallengeParticipation?> GetAsync(Guid explorerId, Guid locationChallengeId, Guid? lobbyId)
    {
        return _dbContext.LocationChallengeParticipations.FirstOrDefaultAsync(participation =>
            participation.ExplorerId == explorerId && participation.LocationChallengeId == locationChallengeId
            && participation.LobbyId == lobbyId);
    }

    public void Add(LocationChallengeParticipation participation)
    {
        _dbContext.LocationChallengeParticipations.Add(participation);
    }
}
