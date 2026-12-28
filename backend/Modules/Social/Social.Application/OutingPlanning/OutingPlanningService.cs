using Shared.Domain.Exceptions;
using Social.Application.Clubs;
using Social.Application.Outings;
using Social.Domain.ChronicleEntries;
using Social.Domain.Clubs;
using Social.Domain.Outings;

namespace Social.Application.OutingPlanning;

// The club is loaded only to be asked about roles; only the outing changes.
public sealed class OutingPlanningService
{
    private readonly IOutingRepository _outingRepository;
    private readonly IClubRepository _clubRepository;
    private readonly IUnitOfWork _unitOfWork;

    public OutingPlanningService(
        IOutingRepository outingRepository,
        IClubRepository clubRepository,
        IUnitOfWork unitOfWork)
    {
        _outingRepository = outingRepository;
        _clubRepository = clubRepository;
        _unitOfWork = unitOfWork;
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
