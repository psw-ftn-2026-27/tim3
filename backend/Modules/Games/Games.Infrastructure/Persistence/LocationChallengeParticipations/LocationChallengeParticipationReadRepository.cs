using Games.Application.LocationChallengeParticipations;
using Games.Application.LocationChallengeSolving;
using Games.Domain.Chains;
using Games.Domain.LocationChallenges;
using Microsoft.EntityFrameworkCore;
using Shared.Domain;

namespace Games.Infrastructure.Persistence.LocationChallengeParticipations;

internal sealed class LocationChallengeParticipationReadRepository : ILocationChallengeParticipationReadRepository
{
    private readonly GamesDbContext _dbContext;

    public LocationChallengeParticipationReadRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PageResult<LocationChallengeToSolveDto>> GetPageAsync(Guid explorerId, int page, int pageSize)
    {
        var challengesToSolve = _dbContext.LocationChallenges
            .Where(locationChallenge => locationChallenge.ChainMembership == null);
        var totalCount = await challengesToSolve.CountAsync();
        var locationChallenges = await challengesToSolve
            .OrderBy(locationChallenge => locationChallenge.Name)
            .ThenBy(locationChallenge => locationChallenge.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(locationChallenge => new
            {
                locationChallenge.Id,
                locationChallenge.Name,
                locationChallenge.StartLocation.Latitude,
                locationChallenge.StartLocation.Longitude,
                locationChallenge.ExperienceGained
            })
            .ToListAsync();
        var statuses = await GetStatusesAsync(explorerId, locationChallenges.Select(locationChallenge => locationChallenge.Id).ToList());

        var items = locationChallenges
            .Select(locationChallenge => new LocationChallengeToSolveDto(locationChallenge.Id, locationChallenge.Name,
                locationChallenge.Latitude, locationChallenge.Longitude, locationChallenge.ExperienceGained,
                statuses.TryGetValue(locationChallenge.Id, out var status) ? ToState(status) : LocationChallengeState.NotStarted))
            .ToList();

        return new PageResult<LocationChallengeToSolveDto>(items, totalCount);
    }

    public async Task<LocationChallengeHuntDto?> GetByIdAsync(Guid explorerId, Guid locationChallengeId, Guid? lobbyId)
    {
        var participation = await _dbContext.LocationChallengeParticipations
            .Where(participation => participation.ExplorerId == explorerId
                && participation.LocationChallengeId == locationChallengeId
                && participation.LobbyId == lobbyId)
            .Select(participation => new
            {
                participation.Status,
                SearchCircle = new SearchCircleDto(participation.SearchCircle.Center.Latitude,
                    participation.SearchCircle.Center.Longitude, participation.SearchCircle.Radius),
                participation.DiscoveredPointIds
            })
            .FirstOrDefaultAsync();
        var discoveredPointIds = participation?.DiscoveredPointIds.ToList() ?? [];

        // A challenge from a competition is solved only in its games, so its photos are revealed only for a lobby
        // of that competition.
        var locationChallenge = await _dbContext.LocationChallenges
            .Where(locationChallenge => locationChallenge.Id == locationChallengeId
                && (lobbyId == null
                    ? locationChallenge.ChainMembership == null
                        || locationChallenge.ChainMembership.Kind != ChainKind.Competition
                    : locationChallenge.ChainMembership!.Kind == ChainKind.Competition
                        && _dbContext.Lobbies.Any(lobby => lobby.Id == lobbyId
                            && lobby.CompetitionId == locationChallenge.ChainMembership.ChainId)))
            .Select(locationChallenge => new
            {
                locationChallenge.Id,
                locationChallenge.Name,
                locationChallenge.ExperienceGained,
                ThematicChallengeId = locationChallenge.ChainMembership!.Kind == ChainKind.ThematicChallenge
                    ? locationChallenge.ChainMembership.ChainId
                    : (Guid?)null
            })
            .FirstOrDefaultAsync();
        if (locationChallenge is null)
        {
            return null;
        }
        var hiddenPoints = await GetHiddenPointCluesAsync(locationChallengeId, discoveredPointIds);

        return new LocationChallengeHuntDto(locationChallenge.Id, locationChallenge.Name,
            locationChallenge.ExperienceGained, ToState(participation?.Status),
            participation?.SearchCircle, hiddenPoints, locationChallenge.ThematicChallengeId);
    }

    public Task<int> GetExperienceSumAsync(Guid explorerId)
    {
        return _dbContext.LocationChallengeParticipations
            .Where(participation => participation.ExplorerId == explorerId)
            .SumAsync(participation => participation.ExperienceGained ?? 0);
    }

    public Task<Dictionary<DateOnly, int>> CountSolvedByDayAsync(DateOnly from, DateOnly to)
    {
        return _dbContext.LocationChallengeParticipations
            .Where(participation => participation.SolvedAt != null
                && DateOnly.FromDateTime(participation.SolvedAt!.Value) >= from
                && DateOnly.FromDateTime(participation.SolvedAt!.Value) <= to)
            .GroupBy(participation => DateOnly.FromDateTime(participation.SolvedAt!.Value))
            .Select(day => new { Date = day.Key, Count = day.Count() })
            .ToDictionaryAsync(day => day.Date, day => day.Count);
    }

    // The status of each listed challenge for this explorer; a challenge without a participation is missing.
    private async Task<Dictionary<Guid, LocationChallengeParticipationStatus>> GetStatusesAsync(Guid explorerId,
        List<Guid> locationChallengeIds)
    {
        return await _dbContext.LocationChallengeParticipations
            .Where(participation => participation.ExplorerId == explorerId
                && locationChallengeIds.Contains(participation.LocationChallengeId))
            .ToDictionaryAsync(participation => participation.LocationChallengeId, participation => participation.Status);
    }

    // The explorer must not learn where a hidden point is before discovering it, so the query
    // selects coordinates only for discovered points and an undiscovered location never leaves the database.
    private async Task<List<HiddenPointClueDto>> GetHiddenPointCluesAsync(Guid locationChallengeId, List<Guid> discoveredPointIds)
    {
        return await _dbContext.LocationChallenges
            .Where(locationChallenge => locationChallenge.Id == locationChallengeId)
            .SelectMany(locationChallenge => locationChallenge.HiddenPoints)
            .Select(hiddenPoint => new { HiddenPoint = hiddenPoint, Discovered = discoveredPointIds.Contains(hiddenPoint.Id) })
            .Select(clue => new HiddenPointClueDto(
                clue.HiddenPoint.Id,
                clue.HiddenPoint.Photo,
                clue.Discovered,
                clue.Discovered ? clue.HiddenPoint.Location.Latitude : null,
                clue.Discovered ? clue.HiddenPoint.Location.Longitude : null))
            .ToListAsync();
    }

    private static LocationChallengeState ToState(LocationChallengeParticipationStatus? status)
    {
        return status switch
        {
            null => LocationChallengeState.NotStarted,
            LocationChallengeParticipationStatus.Active => LocationChallengeState.Active,
            _ => LocationChallengeState.Solved
        };
    }
}
