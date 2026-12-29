using Notifications.Contracts;
using Shared.Domain.Exceptions;
using Social.Application.ChronicleEntries;
using Social.Application.Clubs;
using Social.Application.Outings;
using Social.Domain.ChronicleEntries;
using Social.Domain.Clubs;

namespace Social.Application.OutingClosing;

// The club and the outing are loaded only to be asked; only a new chronicle entry is saved.
public sealed class OutingClosingService
{
    private const string StoryType = "social.club-story";

    private readonly IChronicleEntryRepository _chronicleEntryRepository;
    private readonly IClubRepository _clubRepository;
    private readonly IOutingRepository _outingRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationsApi _notificationsApi;

    public OutingClosingService(
        IChronicleEntryRepository chronicleEntryRepository,
        IClubRepository clubRepository,
        IOutingRepository outingRepository,
        IUnitOfWork unitOfWork,
        INotificationsApi notificationsApi)
    {
        _chronicleEntryRepository = chronicleEntryRepository;
        _clubRepository = clubRepository;
        _outingRepository = outingRepository;
        _unitOfWork = unitOfWork;
        _notificationsApi = notificationsApi;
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

        await NotifyParticipantsAsync(club, entry);

        return entry.Id;
    }

    // The participants of a new story hear that they are in it; the author is not told about their own story.
    private async Task NotifyParticipantsAsync(Club club, ChronicleEntry entry)
    {
        var recipientIds = entry.Details.ParticipantIds.Where(participantId => participantId != entry.AuthorId);
        foreach (var recipientId in recipientIds)
        {
            await _notificationsApi.SendAsync(recipientId, StoryType, "New club story",
                $"{club.Name} published \"{entry.Details.Title}\", and you are in it.",
                $"/social/clubs/{club.Id}/chronicle/{entry.Id}");
        }
    }
}
