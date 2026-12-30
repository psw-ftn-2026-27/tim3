using Games.Application.Chains;
using Games.Application.CompetitionAuthoring;
using Games.Application.ConquestChallengeAuthoring;
using Games.Application.LocationChallengeAuthoring;
using Games.Application.LocationChallenges;
using Games.Application.Quizzes;
using Games.Application.ThematicChallengeAuthoring;
using Games.Application.ThematicChallenges;
using Games.Domain.Chains;
using Games.Domain.LocationChallenges;
using Microsoft.EntityFrameworkCore;
using Shared.Domain;

namespace Games.Infrastructure.Persistence.LocationChallenges;

internal sealed class LocationChallengeReadRepository : ILocationChallengeReadRepository
{
    private readonly GamesDbContext _dbContext;

    public LocationChallengeReadRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PageResult<LocationChallengeSummaryDto>> GetPageAsync(int page, int pageSize)
    {
        var locationChallenges = _dbContext.LocationChallenges
            .Where(locationChallenge => locationChallenge.ChainMembership == null)
            .OrderBy(locationChallenge => locationChallenge.Name)
            .ThenBy(locationChallenge => locationChallenge.Id);

        var totalCount = await locationChallenges.CountAsync();
        var items = await locationChallenges
            .Select(locationChallenge => new LocationChallengeSummaryDto(
                locationChallenge.Id,
                locationChallenge.Name,
                locationChallenge.ExperienceGained,
                locationChallenge.HiddenPoints.Count))
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PageResult<LocationChallengeSummaryDto>(items, totalCount);
    }

    public Task<LocationChallengeDto?> GetByIdAsync(Guid id)
    {
        return _dbContext.LocationChallenges
            .Where(locationChallenge => locationChallenge.Id == id)
            .Select(locationChallenge => new LocationChallengeDto(
                locationChallenge.Id,
                locationChallenge.Name,
                locationChallenge.StartLocation.Latitude,
                locationChallenge.StartLocation.Longitude,
                locationChallenge.ExperienceGained,
                locationChallenge.HiddenPoints
                    .Select(hiddenPoint => new HiddenPointDto(
                        hiddenPoint.Id,
                        hiddenPoint.Photo,
                        hiddenPoint.Location.Latitude,
                        hiddenPoint.Location.Longitude))
                    .ToList(),
                locationChallenge.ChainMembership == null
                    ? null
                    : new ChainMembershipDto(locationChallenge.ChainMembership.Kind, locationChallenge.ChainMembership.ChainId)))
            .FirstOrDefaultAsync();
    }
    public Task<List<ChainChallengeDto>> GetByThematicChallengeAsync(Guid thematicChallengeId)
    {
        return _dbContext.LocationChallenges
            .Where(locationChallenge => locationChallenge.ChainMembership!.Kind == ChainKind.ThematicChallenge
                && locationChallenge.ChainMembership.ChainId == thematicChallengeId)
            .OrderBy(locationChallenge => locationChallenge.Name)
            .ThenBy(locationChallenge => locationChallenge.Id)
            .Select(locationChallenge => new ChainChallengeDto(locationChallenge.Id, ChainChallengeType.LocationChallenge,
                locationChallenge.Name, locationChallenge.ExperienceGained))
            .ToListAsync();
    }

    public Task<List<CompetitionChallengeDto>> GetByCompetitionAsync(Guid competitionId)
    {
        return _dbContext.LocationChallenges
            .Where(locationChallenge => locationChallenge.ChainMembership!.Kind == ChainKind.Competition
                && locationChallenge.ChainMembership.ChainId == competitionId)
            .OrderBy(locationChallenge => locationChallenge.Name)
            .ThenBy(locationChallenge => locationChallenge.Id)
            .Select(locationChallenge => new CompetitionChallengeDto(locationChallenge.Id, ChainChallengeType.LocationChallenge, locationChallenge.Name,
                locationChallenge.StartLocation.Latitude,
                locationChallenge.StartLocation.Longitude))
            .ToListAsync();
    }

    public Task<LocatedLocationChallengeDto?> GetLocatedAsync(Guid id)
    {
        return ProjectToLocated(_dbContext.LocationChallenges.Where(locationChallenge => locationChallenge.Id == id))
            .FirstOrDefaultAsync();
    }

    public Task<List<LocatedLocationChallengeDto>> GetForConquestAsync()
    {
        var locationChallenges = _dbContext.LocationChallenges
            .Where(locationChallenge => locationChallenge.IsForConquest)
            .OrderBy(locationChallenge => locationChallenge.Name)
            .ThenBy(locationChallenge => locationChallenge.Id);

        return ProjectToLocated(locationChallenges).ToListAsync();
    }

    private static IQueryable<LocatedLocationChallengeDto> ProjectToLocated(IQueryable<LocationChallenge> locationChallenges)
    {
        return locationChallenges
            .Select(locationChallenge => new LocatedLocationChallengeDto(
                locationChallenge.Id,
                locationChallenge.Name,
                locationChallenge.IsForConquest,
                new LocationDto(locationChallenge.StartLocation.Latitude, locationChallenge.StartLocation.Longitude)));
    }
}
