namespace Games.Application.CompetitionLobbyGathering;

public sealed record LobbyPlayerDto(Guid ExplorerId, string DisplayName, Guid? TeamId);
