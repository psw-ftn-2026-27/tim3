using Games.Application.Competitions;
using Games.Domain.Lobbies;

namespace Games.Application.CompetitionLobbyGathering;

// SecondsLeft is the time left to start a waiting lobby or to the end of the countdown, null once the game
// begins or the lobby closes. Players are ordered by when they joined; one without a team has no TeamId.
public sealed record LobbyDto(
    Guid Id,
    LobbyState State,
    int? SecondsLeft,
    Guid OpenedBy,
    Guid HostId,
    string HostName,
    List<LobbyPlayerDto> Players,
    List<LobbyTeamDto> Teams,
    CompetitionDto Competition);
