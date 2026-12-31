using Games.Domain.Races;

namespace Games.Application.Races;

public interface IRaceRepository
{
    Task<Race?> GetByLobbyAsync(Guid lobbyId);
    Task<List<Race>> GetByExplorerAsync(Guid explorerId);
    Task<List<Guid>> GetRewardedExplorerIdsAsync(Guid competitionId, DateTime from, DateTime to);
    void Add(Race race);
}
