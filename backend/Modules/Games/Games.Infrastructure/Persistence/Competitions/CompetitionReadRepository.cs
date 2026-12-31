using Games.Application.CompetitionAuthoring;
using Games.Application.CompetitionLobbyGathering;
using Games.Application.Competitions;
using Games.Domain.Competitions;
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

    // The lobbies are left empty here; CompetitionLobbyGatheringQueries completes them, because only a lobby knows its state.
    public async Task<PageResult<ActiveCompetitionDto>> GetActivePageAsync(IReadOnlyCollection<Guid> competitionIdsWithOpenLobby,
        int page, int pageSize)
    {
        var competitions = _dbContext.Competitions
            .Where(competition => competition.Status == CompetitionStatus.Active)
            .OrderByDescending(competition => competitionIdsWithOpenLobby.Contains(competition.Id))
            .ThenBy(competition => competition.Details.Name)
            .ThenBy(competition => competition.Id);

        var totalCount = await competitions.CountAsync();
        var items = await competitions
            .Select(competition => new ActiveCompetitionDto(
                competition.Id,
                competition.Details.Name,
                competition.Details.Description,
                competition.Type,
                competition.Details.ExperienceGained,
                competition.GatheringLocation.Latitude,
                competition.GatheringLocation.Longitude,
                null,
                null,
                null))
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PageResult<ActiveCompetitionDto>(items, totalCount);
    }

    // The chain is left empty here; the queries class that asks completes it from the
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
