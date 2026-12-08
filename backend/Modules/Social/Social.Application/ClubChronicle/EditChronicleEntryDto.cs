namespace Social.Application.ClubChronicle;

public sealed record EditChronicleEntryDto(
    string Title,
    DateOnly OutingDate,
    string Place,
    string Description,
    List<string> Images,
    List<Guid> ParticipantIds);
