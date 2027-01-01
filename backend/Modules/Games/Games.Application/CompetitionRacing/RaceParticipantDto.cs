namespace Games.Application.CompetitionRacing;

// A row of the standings. Id is the ID of the explorer, or of the team in a team competition; IsMine marks the row
// of the asking explorer. Place and FinishedAt are null for one who has not finished.
public sealed record RaceParticipantDto(
    Guid Id,
    string Name,
    bool IsMine,
    int? Place,
    int SolvedCount,
    DateTime? FinishedAt);
