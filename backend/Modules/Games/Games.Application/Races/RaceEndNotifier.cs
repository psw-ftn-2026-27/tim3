using Games.Application.Competitions;
using Games.Application.Lobbies;
using Games.Domain.Races;
using Notifications.Contracts;

namespace Games.Application.Races;

// Any solved challenge and any abandonment can close a race, so the services of all those commands share this class
// to tell the others. A race closed by the passing of time is noticed by no command, so nobody is told about it.
public sealed class RaceEndNotifier
{
    private readonly ILobbyRepository _lobbyRepository;
    private readonly ICompetitionRepository _competitionRepository;
    private readonly INotificationsApi _notificationsApi;

    public RaceEndNotifier(
        ILobbyRepository lobbyRepository,
        ICompetitionRepository competitionRepository,
        INotificationsApi notificationsApi)
    {
        _lobbyRepository = lobbyRepository;
        _competitionRepository = competitionRepository;
        _notificationsApi = notificationsApi;
    }

    // Called after the command has saved. A closed race accepts no commands, so one that is closed now was closed by
    // this command, and the others are told only once. The race is null for a challenge solved outside a race.
    public async Task NotifyOthersIfClosedAsync(Race? race, Guid explorerId)
    {
        if (race?.ClosedAt is null)
        {
            return;
        }

        var lobby = await _lobbyRepository.GetByIdAsync(race.LobbyId);
        var competition = await _competitionRepository.GetByIdAsync(lobby!.CompetitionId);
        var recipientIds = race.Participants
            .SelectMany(participant => participant.Members)
            .Select(member => member.ExplorerId)
            .Where(recipientId => recipientId != explorerId);
        foreach (var recipientId in recipientIds)
        {
            await _notificationsApi.SendAsync(recipientId, "games.competition-finished", "The competition is over",
                $"The competition \"{competition!.Details.Name}\" has ended. See the final standings and your XP.",
                $"/games/lobbies/{race.LobbyId}/play");
        }
    }
}
