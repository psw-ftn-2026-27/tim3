using Games.Domain.Lobbies;
using Shared.Tests;

namespace Games.Tests.Integration.Seeds;

internal static class LobbySeed
{
    // The state of a lobby depends on the current time, so the lobbies are opened relative to the start of the test run.
    private static readonly DateTime OpenedAt = DateTime.UtcNow.AddMinutes(-10);

    // Explorer and SecondExplorer are Wolves, FifthExplorer is alone in Eagles, and ThirdExplorer has no team.
    public static readonly Lobby WaitingTeamLobbyOpenedByExplorer;
    public static readonly LobbyTeam WolvesMadeByExplorer;
    public static readonly LobbyTeam EaglesMadeByFifthExplorer;
    // SixthExplorer hosts and SeventhExplorer is in it too, so it can be started.
    public static readonly Lobby StartableLobbyOpenedBySixthExplorer;
    public static readonly Lobby EmptyLobbyOpenedByEighthExplorer;
    public static readonly Lobby ExpiredLobbyOpenedByEighthExplorer;

    static LobbySeed()
    {
        var teamRace = CompetitionSeed.ActiveTeamRaceWithLobby;
        WaitingTeamLobbyOpenedByExplorer = new(teamRace.Id, 1, WellKnownUsers.Explorer, teamRace.Limits, 2, teamRace.MaxDuration, OpenedAt);
        WaitingTeamLobbyOpenedByExplorer.Join(WellKnownUsers.Explorer, 1, OpenedAt.AddMinutes(1));
        WaitingTeamLobbyOpenedByExplorer.Join(WellKnownUsers.SecondExplorer, 1, OpenedAt.AddMinutes(2));
        WaitingTeamLobbyOpenedByExplorer.Join(WellKnownUsers.ThirdExplorer, 1, OpenedAt.AddMinutes(3));
        WaitingTeamLobbyOpenedByExplorer.Join(WellKnownUsers.FifthExplorer, 1, OpenedAt.AddMinutes(4));
        WolvesMadeByExplorer = WaitingTeamLobbyOpenedByExplorer.CreateTeam(WellKnownUsers.Explorer, "Vukovi", OpenedAt.AddMinutes(5));
        WaitingTeamLobbyOpenedByExplorer.JoinTeam(WellKnownUsers.SecondExplorer, WolvesMadeByExplorer.Id, OpenedAt.AddMinutes(5));
        EaglesMadeByFifthExplorer = WaitingTeamLobbyOpenedByExplorer.CreateTeam(WellKnownUsers.FifthExplorer, "Orlovi", OpenedAt.AddMinutes(5));

        var startableRace = CompetitionSeed.ActiveIndividualRaceWithStartableLobby;
        StartableLobbyOpenedBySixthExplorer = new(startableRace.Id, 1, WellKnownUsers.SixthExplorer, startableRace.Limits, null, startableRace.MaxDuration, OpenedAt);
        StartableLobbyOpenedBySixthExplorer.Join(WellKnownUsers.SixthExplorer, 1, OpenedAt.AddMinutes(1));
        StartableLobbyOpenedBySixthExplorer.Join(WellKnownUsers.SeventhExplorer, 1, OpenedAt.AddMinutes(2));

        var budapestRace = CompetitionSeed.ActiveIndividualRaceWithEmptyLobby;
        EmptyLobbyOpenedByEighthExplorer = new(budapestRace.Id, 1, WellKnownUsers.EighthExplorer, budapestRace.Limits, null, budapestRace.MaxDuration, OpenedAt);

        var raceWithoutLobby = CompetitionSeed.ActiveTeamRace;
        ExpiredLobbyOpenedByEighthExplorer = new(raceWithoutLobby.Id, 1, WellKnownUsers.EighthExplorer, raceWithoutLobby.Limits, 3, raceWithoutLobby.MaxDuration, OpenedAt.AddDays(-1));
    }

    public static Lobby[] All => [WaitingTeamLobbyOpenedByExplorer, StartableLobbyOpenedBySixthExplorer, EmptyLobbyOpenedByEighthExplorer, ExpiredLobbyOpenedByEighthExplorer];
}
