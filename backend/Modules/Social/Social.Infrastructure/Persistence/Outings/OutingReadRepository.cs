using Microsoft.EntityFrameworkCore;
using Social.Application.OutingCalendar;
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

    public Task<List<PuzzleContentRowDto>> GetPuzzleContentsAsync(Guid outingId, List<DateOnly> days)
    {
        return _dbContext.Outings
            .Where(outing => outing.Id == outingId)
            .SelectMany(outing => outing.Parcels)
            .Where(parcel => days.Contains(parcel.Day))
            .Select(parcel => new PuzzleContentRowDto(parcel.Day, parcel.Puzzle.Kind, parcel.Puzzle.Text))
            .ToListAsync();
    }

    public Task<string?> GetDestinationAsync(Guid outingId)
    {
        return _dbContext.Outings
            .Where(outing => outing.Id == outingId)
            .Select(outing => outing.Details.Destination)
            .FirstOrDefaultAsync();
    }
}
