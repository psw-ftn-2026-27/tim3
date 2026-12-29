using System.Globalization;
using Notifications.Contracts;
using Shared.Domain.Exceptions;
using Social.Application.Clubs;
using Social.Application.Outings;
using Social.Domain.ChronicleEntries;
using Social.Domain.Clubs;
using Social.Domain.Outings;

namespace Social.Application.OutingPlanning;

// The club is loaded only to be asked about roles; only the outing changes. The members hear of a
// scheduled or cancelled outing, but never of its destination, which stays a secret until departure.
public sealed class OutingPlanningService
{
    private const string OutingType = "social.club-outing";

    private readonly IOutingRepository _outingRepository;
    private readonly IClubRepository _clubRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationsApi _notificationsApi;

    public OutingPlanningService(
        IOutingRepository outingRepository,
        IClubRepository clubRepository,
        IUnitOfWork unitOfWork,
        INotificationsApi notificationsApi)
    {
        _outingRepository = outingRepository;
        _clubRepository = clubRepository;
        _unitOfWork = unitOfWork;
        _notificationsApi = notificationsApi;
    }

    public async Task<Guid> ScheduleAsync(Guid userId, Guid clubId, ScheduleOutingDto dto)
    {
        var club = await GetClubAsync(clubId);
        var today = ChronicleEntryDetails.TodayInSerbia();
        var upcomingOutings = await _outingRepository.GetOfClubDepartingFromAsync(clubId, today);

        var details = new OutingDetails(dto.Title, dto.DepartureDate, dto.MeetingPlace, dto.GatheringTime,
            dto.WhatToBring, dto.Destination);
        var parcels = dto.Parcels
            .Select(parcel => new OutingParcel(parcel.Day, new Puzzle(parcel.Kind, parcel.Text, parcel.AcceptedAnswers)))
            .ToList();
        var outing = OutingScheduling.Schedule(club, upcomingOutings, userId, details, parcels, today);
        _outingRepository.Add(outing);
        await _unitOfWork.SaveChangesAsync();

        await NotifyMembersAsync(club, outing, userId, "Your first gift is waiting",
            $"{club.Name} scheduled \"{details.Title}\" for {DayOf(outing)}. Open your first gift in the advent calendar.");
        return outing.Id;
    }

    public async Task CancelAsync(Guid userId, Guid clubId, Guid outingId)
    {
        var club = await GetClubAsync(clubId);
        var outing = await _outingRepository.GetInClubAsync(clubId, outingId);
        if (outing is null)
        {
            throw new NotFoundException($"Outing {outingId} does not exist.");
        }

        OutingScheduling.Cancel(club, outing, userId, ChronicleEntryDetails.TodayInSerbia());
        await _unitOfWork.SaveChangesAsync();

        await NotifyMembersAsync(club, outing, userId, "Outing cancelled",
            $"{club.Name} cancelled \"{outing.Details.Title}\", planned for {DayOf(outing)}.");
    }

    // Every member except the organizer, who prepared the gifts, and the user who acted.
    private async Task NotifyMembersAsync(Club club, Outing outing, Guid userId, string title, string text)
    {
        var recipientIds = club.Members
            .Select(member => member.UserId)
            .Where(memberId => memberId != outing.OrganizerId && memberId != userId);
        foreach (var recipientId in recipientIds)
        {
            await _notificationsApi.SendAsync(recipientId, OutingType, title, text, $"/social/clubs/{club.Id}");
        }
    }

    // "Dec 31"
    private static string DayOf(Outing outing)
    {
        return outing.Details.DepartureDate.ToString("MMM d", CultureInfo.InvariantCulture);
    }

    private async Task<Club> GetClubAsync(Guid clubId)
    {
        var club = await _clubRepository.GetByIdAsync(clubId);
        if (club is null)
        {
            throw new NotFoundException($"Club {clubId} does not exist.");
        }
        return club;
    }
}
