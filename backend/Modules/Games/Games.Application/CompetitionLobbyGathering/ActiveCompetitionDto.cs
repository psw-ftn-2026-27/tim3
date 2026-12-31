using Games.Domain.Competitions;
using Games.Domain.Lobbies;

namespace Games.Application.CompetitionLobbyGathering;

// An active competition with its lobby or game in progress; both lobby values are null when it has neither.
// LastFinishedLobbyId is the lobby of its latest finished game, for the link to the result, null when there is none.
public sealed record ActiveCompetitionDto(
    Guid Id,
    string Name,
    string Description,
    CompetitionType Type,
    int ExperienceGained,
    double GatheringLatitude,
    double GatheringLongitude,
    Guid? LobbyId,
    LobbyState? LobbyState,
    Guid? LastFinishedLobbyId);
