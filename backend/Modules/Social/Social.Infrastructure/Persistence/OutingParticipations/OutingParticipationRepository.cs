using Microsoft.EntityFrameworkCore;
using Social.Application.OutingParticipations;
using Social.Domain.OutingParticipations;

namespace Social.Infrastructure.Persistence.OutingParticipations;

internal sealed class OutingParticipationRepository : IOutingParticipationRepository
{
    private readonly SocialDbContext _dbContext;

    public OutingParticipationRepository(SocialDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<OutingParticipation?> GetAsync(Guid outingId, Guid memberId)
    {
        return _dbContext.OutingParticipations
            .FirstOrDefaultAsync(participation => participation.OutingId == outingId && participation.MemberId == memberId);
    }

    public Task<List<OutingParticipation>> GetAllOfOutingAsync(Guid outingId)
    {
        return _dbContext.OutingParticipations
            .Where(participation => participation.OutingId == outingId)
            .ToListAsync();
    }

    public void Add(OutingParticipation participation)
    {
        _dbContext.OutingParticipations.Add(participation);
    }
}
