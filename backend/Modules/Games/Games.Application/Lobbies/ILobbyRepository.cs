using Games.Domain.Lobbies;

namespace Games.Application.Lobbies;

public interface ILobbyRepository
{
    Task<Lobby?> GetByIdAsync(Guid id);
    Task<Lobby?> GetLatestOfCompetitionAsync(Guid competitionId);
    Task<Lobby?> GetLatestOpenedByAsync(Guid explorerId);
    Task<Lobby?> GetLatestJoinedByAsync(Guid explorerId);
    Task<List<Lobby>> GetLatestOfActiveCompetitionsAsync();
    Task<List<Lobby>> GetLatestTwoStartedOfActiveCompetitionsAsync();
    void Add(Lobby lobby);
}
