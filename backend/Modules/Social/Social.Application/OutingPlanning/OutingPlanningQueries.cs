using Shared.Domain.Exceptions;
using Social.Application.Clubs;
using Social.Application.Outings;
using Social.Domain.ChronicleEntries;

namespace Social.Application.OutingPlanning;

public sealed class OutingPlanningQueries
{
    private readonly IClubRepository _clubRepository;
    private readonly IOutingRepository _outingRepository;
    private readonly IOutingReadRepository _outingReadRepository;

    public OutingPlanningQueries(
        IClubRepository clubRepository,
        IOutingRepository outingRepository,
        IOutingReadRepository outingReadRepository)
    {
        _clubRepository = clubRepository;
        _outingRepository = outingRepository;
        _outingReadRepository = outingReadRepository;
    }

    // Which outing is scheduled and whether the user may cancel it are answered by the outing and the
    // club, so the rules are not repeated in SQL; only the fields of the announcement are projected.
    public async Task<ScheduledOutingDto> GetScheduledOutingAsync(Guid userId, Guid clubId)
    {
        // An empty announcement would hide that the club does not exist.
        var club = await _clubRepository.GetByIdAsync(clubId);
        if (club is null)
        {
            throw new NotFoundException($"Club {clubId} does not exist.");
        }
        if (!club.IsMember(userId))
        {
            return new ScheduledOutingDto(null);
        }

        var today = ChronicleEntryDetails.TodayInSerbia();
        var upcomingOutings = await _outingRepository.GetOfClubDepartingFromAsync(clubId, today);
        var outing = upcomingOutings.FirstOrDefault(upcomingOuting => upcomingOuting.IsScheduledOn(today));
        if (outing is null)
        {
            return new ScheduledOutingDto(null);
        }

        var row = await _outingReadRepository.GetAnnouncementAsync(outing.Id);
        if (row is null)
        {
            return new ScheduledOutingDto(null);
        }
        var canCancel = club.IsOwnerOrModerator(userId) && outing.CanBeCancelledOn(today);
        return new ScheduledOutingDto(new OutingAnnouncementDto(row.Id, row.Title, row.DepartureDate, row.MeetingPlace,
            row.GatheringTime, row.WhatToBring, canCancel));
    }
}
