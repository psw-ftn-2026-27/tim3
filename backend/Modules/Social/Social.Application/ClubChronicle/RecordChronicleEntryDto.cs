using Social.Domain.ChronicleEntries;

namespace Social.Application.ClubChronicle;

public sealed record RecordChronicleEntryDto(
    string Title,
    DateOnly OutingDate,
    string Place,
    string Description,
    List<string> Images,
    List<Guid> ParticipantIds,
    EntryKind Kind,
    Placement? Placement);
