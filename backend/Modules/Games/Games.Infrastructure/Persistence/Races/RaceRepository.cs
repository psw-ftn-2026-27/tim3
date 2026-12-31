using Games.Application.Races;
using Games.Domain.Races;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.Races;

internal sealed class RaceRepository : IRaceRepository
{
    private readonly GamesDbContext _dbContext;

    public RaceRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Race?> GetByLobbyAsync(Guid lobbyId)
    {
        return _dbContext.Races.FirstOrDefaultAsync(race => race.LobbyId == lobbyId);
    }

    public Task<List<Race>> GetByExplorerAsync(Guid explorerId)
    {
        return _dbContext.Races
            .Where(race => race.Participants.Any(participant =>
                participant.Members.Any(member => member.ExplorerId == explorerId)))
            .ToListAsync();
    }

    public Task<List<Guid>> GetRewardedExplorerIdsAsync(Guid competitionId, DateTime from, DateTime to)
    {
        return _dbContext.Races
            .Where(race => _dbContext.Lobbies.Any(lobby => lobby.Id == race.LobbyId && lobby.CompetitionId == competitionId))
            .SelectMany(race => race.Participants)
            .Where(participant => participant.FinishedAt >= from && participant.FinishedAt < to)
            .SelectMany(participant => participant.Members)
            .Where(member => member.ExperienceGained > 0)
            .Select(member => member.ExplorerId)
            .Distinct()
            .ToListAsync();
    }

    public void Add(Race race)
    {
        _dbContext.Races.Add(race);
    }
}
