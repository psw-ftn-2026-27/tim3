using Shared.Domain.Exceptions;
using Social.Application.Clubs;
using Social.Application.OutingParticipations;
using Social.Application.Outings;
using Social.Domain.ChronicleEntries;
using Social.Domain.Clubs;
using Social.Domain.OutingParticipations;
using Social.Domain.Outings;

namespace Social.Application.OutingCalendar;

// The club and the outing are loaded only to be asked; only the member's participation changes.
public sealed class OutingCalendarService
{
    private readonly IOutingParticipationRepository _participationRepository;
    private readonly IOutingRepository _outingRepository;
    private readonly IClubRepository _clubRepository;
    private readonly IUnitOfWork _unitOfWork;

    public OutingCalendarService(
        IOutingParticipationRepository participationRepository,
        IOutingRepository outingRepository,
        IClubRepository clubRepository,
        IUnitOfWork unitOfWork)
    {
        _participationRepository = participationRepository;
        _outingRepository = outingRepository;
        _clubRepository = clubRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task OpenParcelAsync(Guid userId, Guid clubId, Guid outingId, DateOnly day)
    {
        var club = await GetClubAsync(clubId);
        var outing = await GetOutingAsync(clubId, outingId);
        var participation = await _participationRepository.GetAsync(outingId, userId);

        var changed = ParcelSolving.OpenParcel(new ParcelSolver(club, outing, participation, userId), day,
            ChronicleEntryDetails.TodayInSerbia());
        await SaveAsync(participation, changed);
    }

    public async Task<AnswerOutcomeDto> SubmitAnswerAsync(Guid userId, Guid clubId, Guid outingId, DateOnly day, SubmitAnswerDto dto)
    {
        var club = await GetClubAsync(clubId);
        var outing = await GetOutingAsync(clubId, outingId);
        var participation = await _participationRepository.GetAsync(outingId, userId);

        var changed = ParcelSolving.SubmitAnswer(new ParcelSolver(club, outing, participation, userId), day, dto.Answer,
            ChronicleEntryDetails.TodayInSerbia());
        await SaveAsync(participation, changed);

        // A solved puzzle is not answered again, so after this answer it is solved only if the answer was correct.
        var isSolved = changed.Progress.First(progress => progress.Day == day).IsSolved;
        return new AnswerOutcomeDto(isSolved);
    }

    public async Task DismissInvitationAsync(Guid userId, Guid clubId, Guid outingId)
    {
        var club = await GetClubAsync(clubId);
        var outing = await GetOutingAsync(clubId, outingId);
        var participation = await _participationRepository.GetAsync(outingId, userId);

        var changed = ParcelSolving.DismissInvitation(new ParcelSolver(club, outing, participation, userId),
            ChronicleEntryDetails.TodayInSerbia());
        await SaveAsync(participation, changed);
    }

    // A participation that did not exist before is new and must be added; an existing one is tracked.
    private async Task SaveAsync(OutingParticipation? loaded, OutingParticipation changed)
    {
        if (loaded is null)
        {
            _participationRepository.Add(changed);
        }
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

    private async Task<Outing> GetOutingAsync(Guid clubId, Guid outingId)
    {
        var outing = await _outingRepository.GetInClubAsync(clubId, outingId);
        if (outing is null)
        {
            throw new NotFoundException($"Outing {outingId} does not exist.");
        }
        return outing;
    }
}
