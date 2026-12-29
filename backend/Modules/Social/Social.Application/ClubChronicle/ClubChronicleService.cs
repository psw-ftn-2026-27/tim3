using Shared.Domain.Exceptions;
using Social.Application.ChronicleEntries;
using Social.Application.Clubs;
using Social.Domain.ChronicleEntries;
using Social.Domain.Clubs;

namespace Social.Application.ClubChronicle;

// The club is loaded only to be asked about roles and membership; only the entry changes.
public sealed class ClubChronicleService
{
    private readonly IChronicleEntryRepository _chronicleEntryRepository;
    private readonly IClubRepository _clubRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ClubChronicleService(
        IChronicleEntryRepository chronicleEntryRepository,
        IClubRepository clubRepository,
        IUnitOfWork unitOfWork)
    {
        _chronicleEntryRepository = chronicleEntryRepository;
        _clubRepository = clubRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> RecordEntryAsync(Guid userId, Guid clubId, RecordChronicleEntryDto dto)
    {
        var club = await GetClubAsync(clubId);

        var details = new ChronicleEntryDetails(dto.Title, dto.OutingDate, dto.Place, dto.Description,
            dto.Images, dto.ParticipantIds, new EntryKindAndPlacement(dto.Kind, dto.Placement));
        var entry = ChronicleRecording.Record(club, userId, null, details);
        _chronicleEntryRepository.Add(entry);
        await _unitOfWork.SaveChangesAsync();

        return entry.Id;
    }

    public async Task EditEntryAsync(Guid userId, Guid clubId, Guid entryId, EditChronicleEntryDto dto)
    {
        var club = await GetClubAsync(clubId);
        var entry = await GetEntryAsync(clubId, entryId);

        var details = new ChronicleEntryDetails(dto.Title, dto.OutingDate, dto.Place, dto.Description,
            dto.Images, dto.ParticipantIds, new EntryKindAndPlacement(dto.Kind, dto.Placement));
        ChronicleRecording.Edit(club, entry, userId, details);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task DeleteEntryAsync(Guid userId, Guid clubId, Guid entryId)
    {
        var club = await GetClubAsync(clubId);
        var entry = await GetEntryAsync(clubId, entryId);

        ChronicleRecording.EnsureCanBeDeletedBy(club, entry, userId);
        _chronicleEntryRepository.Remove(entry);
        await _unitOfWork.SaveChangesAsync();
    }

    // The club is not loaded: removing oneself does not depend on membership or role.
    public async Task RemoveMeFromEntryAsync(Guid userId, Guid clubId, Guid entryId)
    {
        var entry = await GetEntryAsync(clubId, entryId);

        entry.RemoveSelf(userId);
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

    private async Task<ChronicleEntry> GetEntryAsync(Guid clubId, Guid entryId)
    {
        var entry = await _chronicleEntryRepository.GetInClubAsync(clubId, entryId);
        if (entry is null)
        {
            throw new NotFoundException($"Chronicle entry {entryId} does not exist.");
        }
        return entry;
    }
}
