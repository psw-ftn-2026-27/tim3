using Microsoft.EntityFrameworkCore;
using Shared.Domain;
using Social.Application.ChronicleEntries;
using Social.Application.ClubChronicle;
using Social.Domain.ChronicleEntries;

namespace Social.Infrastructure.Persistence.ChronicleEntries;

internal sealed class ChronicleEntryReadRepository : IChronicleEntryReadRepository
{
    private readonly SocialDbContext _dbContext;

    public ChronicleEntryReadRepository(SocialDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PageResult<ChronicleEntryRowDto>> GetPageOfClubAsync(Guid clubId, EntryKind? kind, int page, int pageSize)
    {
        var entries = _dbContext.ChronicleEntries
            .Where(entry => entry.ClubId == clubId)
            .Where(entry => kind == null || entry.Details.KindAndPlacement.Kind == kind)
            .OrderByDescending(entry => entry.Details.OutingDate)
            .ThenBy(entry => entry.Id);

        var totalCount = await entries.CountAsync();
        var items = await ProjectToRows(entries)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PageResult<ChronicleEntryRowDto>(items, totalCount);
    }

    public Task<ChronicleEntryRowDto?> GetInClubAsync(Guid clubId, Guid entryId)
    {
        return ProjectToRows(_dbContext.ChronicleEntries.Where(entry => entry.Id == entryId && entry.ClubId == clubId))
            .FirstOrDefaultAsync();
    }

    public Task<List<ClubOutingDto>> GetOutingsAsync(DateOnly from, DateOnly to)
    {
        return _dbContext.ChronicleEntries
            .Where(entry => entry.Details.OutingDate >= from && entry.Details.OutingDate <= to)
            .Select(entry => new ClubOutingDto(entry.ClubId, entry.Details.OutingDate))
            .Distinct()
            .ToListAsync();
    }

    private static IQueryable<ChronicleEntryRowDto> ProjectToRows(IQueryable<ChronicleEntry> entries)
    {
        return entries
            .Select(entry => new ChronicleEntryRowDto(
                entry.Id,
                entry.ClubId,
                entry.AuthorId,
                entry.Details.Title,
                entry.Details.OutingDate,
                entry.Details.Place,
                entry.Details.Description,
                entry.Details.Images,
                entry.Details.ParticipantIds,
                entry.Details.KindAndPlacement.Kind,
                entry.Details.KindAndPlacement.Placement));
    }
}
