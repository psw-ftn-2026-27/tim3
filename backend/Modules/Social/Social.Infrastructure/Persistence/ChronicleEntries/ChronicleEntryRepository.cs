using Microsoft.EntityFrameworkCore;
using Social.Application.ChronicleEntries;
using Social.Domain.ChronicleEntries;

namespace Social.Infrastructure.Persistence.ChronicleEntries;

internal sealed class ChronicleEntryRepository : IChronicleEntryRepository
{
    private readonly SocialDbContext _dbContext;

    public ChronicleEntryRepository(SocialDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<ChronicleEntry?> GetInClubAsync(Guid clubId, Guid entryId)
    {
        return _dbContext.ChronicleEntries.FirstOrDefaultAsync(entry => entry.Id == entryId && entry.ClubId == clubId);
    }

    public Task<List<ChronicleEntry>> GetAllOfClubAsync(Guid clubId)
    {
        return _dbContext.ChronicleEntries.Where(entry => entry.ClubId == clubId).ToListAsync();
    }

    public Task<ChronicleEntry?> GetOfOutingAsync(Guid outingId)
    {
        return _dbContext.ChronicleEntries.FirstOrDefaultAsync(entry => entry.OutingId == outingId);
    }

    public void Add(ChronicleEntry entry)
    {
        _dbContext.ChronicleEntries.Add(entry);
    }

    public void Remove(ChronicleEntry entry)
    {
        _dbContext.ChronicleEntries.Remove(entry);
    }
}
