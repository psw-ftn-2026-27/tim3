using Shared.Domain.Exceptions;
using Social.Application.Clubs;
using Social.Application.OutingParticipations;
using Social.Application.Outings;
using Social.Domain.ChronicleEntries;
using Social.Domain.Clubs;
using Social.Domain.OutingParticipations;
using Social.Domain.Outings;

namespace Social.Application.OutingCalendar;

public sealed class OutingCalendarQueries
{
    private readonly IClubRepository _clubRepository;
    private readonly IOutingRepository _outingRepository;
    private readonly IOutingParticipationRepository _participationRepository;
    private readonly IOutingReadRepository _outingReadRepository;

    public OutingCalendarQueries(
        IClubRepository clubRepository,
        IOutingRepository outingRepository,
        IOutingParticipationRepository participationRepository,
        IOutingReadRepository outingReadRepository)
    {
        _clubRepository = clubRepository;
        _outingRepository = outingRepository;
        _participationRepository = participationRepository;
        _outingReadRepository = outingReadRepository;
    }

    // The club, the outing, the participation and ParcelSolving decide what the user may see; only the
    // puzzles of unlocked days and the revealed destination are read, and never the accepted answers.
    public async Task<ClubCalendarDto> GetCalendarAsync(Guid userId, Guid clubId)
    {
        var club = await GetClubAsync(clubId);
        if (!club.IsMember(userId))
        {
            return new ClubCalendarDto(null);
        }

        var today = ChronicleEntryDetails.TodayInSerbia();
        var upcomingOutings = await _outingRepository.GetOfClubDepartingFromAsync(clubId, today);
        var outing = upcomingOutings.FirstOrDefault(upcomingOuting => upcomingOuting.IsScheduledOn(today));
        if (outing is null)
        {
            return new ClubCalendarDto(null);
        }
        var participation = await _participationRepository.GetAsync(outing.Id, userId);

        return new ClubCalendarDto(await ToCalendarAsync(new ParcelSolver(club, outing, participation, userId), today));
    }

    private async Task<Club> GetClubAsync(Guid clubId)
    {
        // An empty calendar would hide that the club does not exist.
        var club = await _clubRepository.GetByIdAsync(clubId);
        if (club is null)
        {
            throw new NotFoundException($"Club {clubId} does not exist.");
        }
        return club;
    }

    private async Task<OutingCalendarDto> ToCalendarAsync(ParcelSolver solver, DateOnly today)
    {
        var outing = solver.Outing;
        var unlockedDays = outing.Parcels
            .Select(parcel => parcel.Day)
            .Where(day => outing.IsParcelUnlockedOn(day, today))
            .ToList();
        var contents = await _outingReadRepository.GetPuzzleContentsAsync(outing.Id, unlockedDays);
        var destination = outing.IsDestinationRevealedOn(today)
            ? await _outingReadRepository.GetDestinationAsync(outing.Id)
            : null;

        return new OutingCalendarDto(
            outing.Id,
            ParcelSolving.ShouldInvite(solver, today),
            ParcelSolving.CanSolve(solver, today),
            destination,
            ToParcels(outing, solver.Participation, contents, today));
    }

    // One parcel for each day of the outing, with the user's progress and, for an unlocked day, its puzzle.
    private static List<CalendarParcelDto> ToParcels(Outing outing, OutingParticipation? participation,
        List<PuzzleContentRowDto> contents, DateOnly today)
    {
        return outing.Parcels
            .Select(parcel =>
            {
                var content = contents.FirstOrDefault(row => row.Day == parcel.Day);
                var progress = participation?.Progress.FirstOrDefault(existing => existing.Day == parcel.Day);
                return new CalendarParcelDto(parcel.Day, StateOf(outing.IsParcelUnlockedOn(parcel.Day, today), parcel.Day, today),
                    progress?.IsOpened ?? false, progress?.IsSolved ?? false, content?.Kind, content?.Text);
            })
            .ToList();
    }

    private static ParcelState StateOf(bool isUnlocked, DateOnly day, DateOnly today)
    {
        if (!isUnlocked)
        {
            return ParcelState.Locked;
        }
        return day == today ? ParcelState.Today : ParcelState.Past;
    }
}
