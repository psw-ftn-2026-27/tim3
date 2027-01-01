using Games.Application.Lobbies;
using Games.Domain.Competitions;
using Games.Domain.Lobbies;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.Lobbies;

internal sealed class LobbyRepository : ILobbyRepository
{
    private readonly GamesDbContext _dbContext;

    public LobbyRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Lobby?> GetByIdAsync(Guid id)
    {
        return _dbContext.Lobbies.FirstOrDefaultAsync(lobby => lobby.Id == id);
    }

    public Task<Lobby?> GetLatestOfCompetitionAsync(Guid competitionId)
    {
        return _dbContext.Lobbies
            .Where(lobby => lobby.CompetitionId == competitionId)
            .OrderByDescending(lobby => lobby.Number)
            .FirstOrDefaultAsync();
    }

    public Task<Lobby?> GetLatestOpenedByAsync(Guid explorerId)
    {
        return _dbContext.Lobbies
            .Where(lobby => lobby.OpenedBy == explorerId)
            .OrderByDescending(lobby => lobby.OpenedAt)
            .FirstOrDefaultAsync();
    }

    // The latest by when the explorer joined, not by when the lobby was opened.
    public Task<Lobby?> GetLatestJoinedByAsync(Guid explorerId)
    {
        return _dbContext.Lobbies
            .Where(lobby => lobby.Members.Any(member => member.ExplorerId == explorerId))
            .OrderByDescending(lobby => lobby.Members
                .Where(member => member.ExplorerId == explorerId)
                .Max(member => member.JoinNumber))
            .FirstOrDefaultAsync();
    }

    public Task<List<Lobby>> GetLatestOfActiveCompetitionsAsync()
    {
        return _dbContext.Competitions
            .Where(competition => competition.Status == CompetitionStatus.Active)
            .SelectMany(competition => _dbContext.Lobbies
                .Where(lobby => lobby.CompetitionId == competition.Id)
                .OrderByDescending(lobby => lobby.Number)
                .Take(1))
            .ToListAsync();
    }

    // Started means that the countdown began and nobody closed the lobby. Whether its game has begun, or is over, is
    // derived by the lobby from the current time.
    public Task<List<Lobby>> GetLatestTwoStartedOfActiveCompetitionsAsync()
    {
        return _dbContext.Competitions
            .Where(competition => competition.Status == CompetitionStatus.Active)
            .SelectMany(competition => _dbContext.Lobbies
                .Where(lobby => lobby.CompetitionId == competition.Id
                    && lobby.CountdownStartedAt != null
                    && lobby.ClosedAt == null)
                .OrderByDescending(lobby => lobby.Number)
                .Take(2))
            .ToListAsync();
    }

    public void Add(Lobby lobby)
    {
        _dbContext.Lobbies.Add(lobby);
    }
}
