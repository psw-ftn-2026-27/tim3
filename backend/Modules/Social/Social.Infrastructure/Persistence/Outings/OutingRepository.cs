using Microsoft.EntityFrameworkCore;
using Social.Application.Outings;
using Social.Domain.Outings;

namespace Social.Infrastructure.Persistence.Outings;

internal sealed class OutingRepository : IOutingRepository
{
    private readonly SocialDbContext _dbContext;

    public OutingRepository(SocialDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Outing?> GetInClubAsync(Guid clubId, Guid outingId)
    {
        return _dbContext.Outings.FirstOrDefaultAsync(outing => outing.Id == outingId && outing.ClubId == clubId);
    }

    public Task<List<Outing>> GetOfClubDepartingFromAsync(Guid clubId, DateOnly from)
    {
        return _dbContext.Outings
            .Where(outing => outing.ClubId == clubId && outing.Details.DepartureDate >= from)
            .ToListAsync();
    }

    public Task<List<Outing>> GetOfClubDepartedBeforeWithoutEntryAsync(Guid clubId, DateOnly before)
    {
        return _dbContext.Outings
            .Where(outing => outing.ClubId == clubId && outing.Details.DepartureDate < before)
            .Where(outing => !_dbContext.ChronicleEntries.Any(entry => entry.OutingId == outing.Id))
            .ToListAsync();
    }

    public void Add(Outing outing)
    {
        _dbContext.Outings.Add(outing);
    }
}
