using Games.Application.CompetitionAuthoring;
using Games.Application.Competitions;
using Microsoft.EntityFrameworkCore;
using Shared.Domain;

namespace Games.Infrastructure.Persistence.Competitions;

internal sealed class CompetitionReadRepository : ICompetitionReadRepository
{
    private readonly GamesDbContext _dbContext;

    public CompetitionReadRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PageResult<CompetitionSummaryDto>> GetPageAsync(int page, int pageSize)
    {
        var competitions = _dbContext.Competitions
            .OrderBy(competition => competition.Details.Name)
            .ThenBy(competition => competition.Id);

        var totalCount = await competitions.CountAsync();
        var items = await competitions
            .Select(competition => new CompetitionSummaryDto(
                competition.Id,
                competition.Details.Name,
                competition.Type,
                competition.Details.ExperienceGained,
                competition.Status))
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PageResult<CompetitionSummaryDto>(items, totalCount);
    }

    // The chain is left empty here; CompetitionAuthoringQueries completes it from the
    // read repositories of the chained challenges.
    public Task<CompetitionDto?> GetByIdAsync(Guid id)
    {
        return _dbContext.Competitions
            .Where(competition => competition.Id == id)
            .Select(competition => new CompetitionDto(
                competition.Id,
                competition.Details.Name,
                competition.Details.Description,
                competition.Type,
                competition.Status,
                competition.Details.ExperienceGained,
                competition.GatheringLocation.Latitude,
                competition.GatheringLocation.Longitude,
                competition.Limits.MaxParticipants,
                competition.Limits.MaxTeamSize,
                (int)competition.MaxDuration.TotalMinutes,
                new List<CompetitionChallengeDto>()))
            .FirstOrDefaultAsync();
    }
}
