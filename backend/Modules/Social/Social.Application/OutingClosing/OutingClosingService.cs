using Shared.Domain.Exceptions;
using Social.Application.ChronicleEntries;
using Social.Application.Clubs;
using Social.Application.Outings;
using Social.Domain.ChronicleEntries;

namespace Social.Application.OutingClosing;

// The club and the outing are loaded only to be asked; only a new chronicle entry is saved.
public sealed class OutingClosingService
{
    private readonly IChronicleEntryRepository _chronicleEntryRepository;
    private readonly IClubRepository _clubRepository;
    private readonly IOutingRepository _outingRepository;
    private readonly IUnitOfWork _unitOfWork;

    public OutingClosingService(
        IChronicleEntryRepository chronicleEntryRepository,
        IClubRepository clubRepository,
        IOutingRepository outingRepository,
        IUnitOfWork unitOfWork)
    {
        _chronicleEntryRepository = chronicleEntryRepository;
        _clubRepository = clubRepository;
        _outingRepository = outingRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> RecordAttendanceAsync(Guid userId, Guid clubId, Guid outingId, RecordAttendanceDto dto)
    {
        var club = await _clubRepository.GetByIdAsync(clubId);
        if (club is null)
        {
            throw new NotFoundException($"Club {clubId} does not exist.");
        }
        var outing = await _outingRepository.GetInClubAsync(clubId, outingId);
        if (outing is null)
        {
            throw new NotFoundException($"Outing {outingId} does not exist.");
        }
        var existingEntry = await _chronicleEntryRepository.GetOfOutingAsync(outingId);

        var entry = OutingWrapUp.Record(new AttendanceRecorder(club, outing, existingEntry, userId), dto.ParticipantIds,
            dto.Description, ChronicleEntryDetails.TodayInSerbia());
        _chronicleEntryRepository.Add(entry);
        await _unitOfWork.SaveChangesAsync();

        return entry.Id;
    }
}
