using Microsoft.EntityFrameworkCore;
using Social.Application.OutingPlanning;
using Social.Application.Outings;

namespace Social.Infrastructure.Persistence.Outings;

internal sealed class OutingReadRepository : IOutingReadRepository
{
    private readonly SocialDbContext _dbContext;

    public OutingReadRepository(SocialDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<OutingAnnouncementRowDto?> GetAnnouncementAsync(Guid outingId)
    {
        return _dbContext.Outings
            .Where(outing => outing.Id == outingId)
            .Select(outing => new OutingAnnouncementRowDto(
                outing.Id,
                outing.Details.Title,
                outing.Details.DepartureDate,
                outing.Details.MeetingPlace,
                outing.Details.GatheringTime,
                outing.Details.WhatToBring))
            .FirstOrDefaultAsync();
    }
}
