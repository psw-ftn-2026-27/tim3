using Games.Domain.LocationChallenges;

namespace Games.Application.LocationChallengeParticipations;

public interface ILocationChallengeParticipationRepository
{
    Task<List<LocationChallengeParticipation>> GetByExplorerAsync(Guid explorerId);
    Task<List<LocationChallengeParticipation>> GetByExplorerInThematicChallengeAsync(Guid explorerId, Guid? thematicChallengeId);
    Task<List<LocationChallengeParticipation>> GetByExplorerInLobbyAsync(Guid explorerId, Guid lobbyId);
    Task<LocationChallengeParticipation?> GetAsync(Guid explorerId, Guid locationChallengeId, Guid? lobbyId);
    void Add(LocationChallengeParticipation participation);
}
