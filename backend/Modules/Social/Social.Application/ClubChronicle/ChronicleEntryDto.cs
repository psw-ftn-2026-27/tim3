using Social.Application.Clubs;
using Social.Domain.ChronicleEntries;

namespace Social.Application.ClubChronicle;

// Participants include former members of the club who were listed while they were members. An entry
// recorded from the wrap-up of an outing, whose gifts were opened in the advent calendar, says so.
public sealed record ChronicleEntryDto(
    Guid Id,
    Guid ClubId,
    Guid AuthorId,
    string Title,
    DateOnly OutingDate,
    string Place,
    string Description,
    List<string> Images,
    List<ClubUserDto> Participants,
    EntryKind Kind,
    Placement? Placement,
    bool IsFromAdventCalendar);
