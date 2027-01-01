using Games.Domain.Competitions;
using Games.Domain.ExplorerExperiences;
using Games.Domain.Lobbies;
using Games.Domain.Races;

namespace Games.Tests.Unit.Races;

// Lobbies whose game begins at the given moment, and what is needed to solve challenges in their races. Shared by the
// tests of the race and of the three kinds of challenges.
internal static class RaceExamples
{
    public static readonly TimeSpan MaxDuration = TimeSpan.FromHours(1);

    public static Lobby IndividualLobby(DateTime gameStartsAt, params Guid[] players)
    {
        var lobby = new Lobby(Guid.NewGuid(), 1, players[0], new ParticipantLimits(10, null), null, MaxDuration, gameStartsAt.AddMinutes(-10));
        foreach (var player in players)
        {
            lobby.Join(player, 1, gameStartsAt.AddMinutes(-9));
        }
        lobby.Start(players[0], gameStartsAt - Lobby.CountdownDuration);
        return lobby;
    }

    // Every team is given as its members, and its first member makes it.
    public static Lobby TeamLobby(DateTime gameStartsAt, params Guid[][] teams)
    {
        var lobby = new Lobby(Guid.NewGuid(), 1, teams[0][0], new ParticipantLimits(5, 3), 2, MaxDuration, gameStartsAt.AddMinutes(-10));
        for (var i = 0; i < teams.Length; i++)
        {
            foreach (var player in teams[i])
            {
                lobby.Join(player, 1, gameStartsAt.AddMinutes(-9));
            }
            var team = lobby.CreateTeam(teams[i][0], $"Tim {i + 1}", gameStartsAt.AddMinutes(-8));
            foreach (var player in teams[i].Skip(1))
            {
                lobby.JoinTeam(player, team.Id, gameStartsAt.AddMinutes(-8));
            }
        }
        lobby.Start(teams[0][0], gameStartsAt - Lobby.CountdownDuration);
        return lobby;
    }

    // The total experience of everybody in the race starts at zero.
    public static CompetitionRun RunOf(Lobby lobby, Race race, int competitionExperience, params Guid[] rewardedToday) =>
        new(race, lobby, competitionExperience,
            lobby.Members.Select(member => new ExplorerExperience(member.ExplorerId, 0)).ToList(), rewardedToday);
}
