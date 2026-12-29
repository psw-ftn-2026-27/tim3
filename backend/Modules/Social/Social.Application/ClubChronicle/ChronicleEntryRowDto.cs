using Social.Domain.ChronicleEntries;

namespace Social.Application.ClubChronicle;

// What the read repository knows about an entry: participant IDs only. The display names come
// from Identity, so ClubChronicleQueries turns this into a ChronicleEntryDto.
public sealed record ChronicleEntryRowDto(
    Guid Id,
    Guid ClubId,
    Guid AuthorId,
    string Title,
    DateOnly OutingDate,
    string Place,
    string Description,
    List<string> Images,
    List<Guid> ParticipantIds,
    EntryKind Kind,
    Placement? Placement,
    bool IsFromAdventCalendar);
