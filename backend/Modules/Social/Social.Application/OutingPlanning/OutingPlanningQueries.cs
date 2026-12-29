using Shared.Domain.Exceptions;
using Social.Application.ChronicleEntries;
using Social.Application.Clubs;
using Social.Application.Outings;
using Social.Domain.ChronicleEntries;
using Social.Domain.Clubs;
using Social.Domain.Outings;

namespace Social.Application.OutingPlanning;

public sealed class OutingPlanningQueries
{
    private readonly IClubRepository _clubRepository;
    private readonly IOutingRepository _outingRepository;
    private readonly IOutingReadRepository _outingReadRepository;
    private readonly IChronicleEntryRepository _chronicleEntryRepository;

    public OutingPlanningQueries(
        IClubRepository clubRepository,
        IOutingRepository outingRepository,
        IOutingReadRepository outingReadRepository,
        IChronicleEntryRepository chronicleEntryRepository)
    {
        _clubRepository = clubRepository;
        _outingRepository = outingRepository;
        _outingReadRepository = outingReadRepository;
        _chronicleEntryRepository = chronicleEntryRepository;
    }

    // Which outing is scheduled and whether the user may cancel it are answered by the outing and the
    // club, so the rules are not repeated in SQL; only the fields of the announcement are projected. Whether
    // the user may wrap the outing up is answered by OutingWrapUp, so the client never compares dates.
    public async Task<ScheduledOutingDto> GetScheduledOutingAsync(Guid userId, Guid clubId)
    {
        var club = await GetClubAsync(clubId);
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

        return new ScheduledOutingDto(await ToAnnouncementAsync(club, outing, userId, today));
    }

    private async Task<Club> GetClubAsync(Guid clubId)
    {
        // An empty announcement would hide that the club does not exist.
        var club = await _clubRepository.GetByIdAsync(clubId);
        if (club is null)
        {
            throw new NotFoundException($"Club {clubId} does not exist.");
        }
        return club;
    }

    private async Task<OutingAnnouncementDto?> ToAnnouncementAsync(Club club, Outing outing, Guid userId, DateOnly today)
    {
        var row = await _outingReadRepository.GetAnnouncementAsync(outing.Id);
        if (row is null)
        {
            return null;
        }
        var existingEntry = await _chronicleEntryRepository.GetOfOutingAsync(outing.Id);
        var canCancel = club.IsOwnerOrModerator(userId) && outing.CanBeCancelledOn(today);
        var canWrapUp = club.IsOwnerOrModerator(userId) && OutingWrapUp.AwaitsWrapUp(outing, existingEntry, today);
        return new OutingAnnouncementDto(row.Id, row.Title, row.DepartureDate, row.MeetingPlace,
            row.GatheringTime, row.WhatToBring, canCancel, canWrapUp);
    }
}
