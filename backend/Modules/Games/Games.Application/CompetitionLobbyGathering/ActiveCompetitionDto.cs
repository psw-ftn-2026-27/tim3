using Games.Domain.Competitions;
using Games.Domain.Lobbies;

namespace Games.Application.CompetitionLobbyGathering;

// An active competition with its lobby or game in progress; both lobby values are null when it has neither.
public sealed record ActiveCompetitionDto(
    Guid Id,
    string Name,
    string Description,
    CompetitionType Type,
    int ExperienceGained,
    double GatheringLatitude,
    double GatheringLongitude,
    Guid? LobbyId,
    LobbyState? LobbyState);
