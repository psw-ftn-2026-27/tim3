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
    public static readonly Lobby ApatinLobbyInPlay;
    public static readonly Lobby FinishedBecejLobby;
    public static readonly Lobby BecejLobbyInPlayWithoutStoredRace;
    public static readonly Lobby KulaLobbyInPlay;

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

        var apatinRace = CompetitionSeed.ActiveApatinRace;
        ApatinLobbyInPlay = new(apatinRace.Id, 1, RacingExplorers.AlmostFinished, apatinRace.Limits, null, apatinRace.MaxDuration, OpenedAt);
        ApatinLobbyInPlay.Join(RacingExplorers.AlmostFinished, 1, OpenedAt.AddMinutes(1));
        ApatinLobbyInPlay.Join(RacingExplorers.AtTheStart, 1, OpenedAt.AddMinutes(2));
        ApatinLobbyInPlay.Join(RacingExplorers.BeforeLastQuizAnswer, 1, OpenedAt.AddMinutes(3));
        ApatinLobbyInPlay.Start(RacingExplorers.AlmostFinished, OpenedAt.AddMinutes(4));

        var becejRace = CompetitionSeed.ActiveBecejRace;
        FinishedBecejLobby = new(becejRace.Id, 1, RacingExplorers.YesterdaysWinner, becejRace.Limits, null, becejRace.MaxDuration, OpenedAt.AddDays(-1));
        FinishedBecejLobby.Join(RacingExplorers.YesterdaysWinner, 1, OpenedAt.AddDays(-1).AddMinutes(1));
        FinishedBecejLobby.Join(RacingExplorers.YesterdaysLoser, 1, OpenedAt.AddDays(-1).AddMinutes(2));
        FinishedBecejLobby.Start(RacingExplorers.YesterdaysWinner, OpenedAt.AddDays(-1).AddMinutes(3));
        // The winner needed 10 minutes, see RaceSeed, so the timer ran out after 15.
        FinishedBecejLobby.EndGameAt(FinishedBecejLobby.GameStartsAt!.Value.AddMinutes(15));

        BecejLobbyInPlayWithoutStoredRace = new(becejRace.Id, 2, RacingExplorers.YesterdaysWinner, becejRace.Limits, null, becejRace.MaxDuration, OpenedAt);
        BecejLobbyInPlayWithoutStoredRace.Join(RacingExplorers.YesterdaysWinner, 2, OpenedAt.AddMinutes(1));
        BecejLobbyInPlayWithoutStoredRace.Join(RacingExplorers.YesterdaysLoser, 2, OpenedAt.AddMinutes(2));
        BecejLobbyInPlayWithoutStoredRace.Start(RacingExplorers.YesterdaysWinner, OpenedAt.AddMinutes(3));

        var kulaRace = CompetitionSeed.ActiveKulaTeamRace;
        KulaLobbyInPlay = new(kulaRace.Id, 1, RacingExplorers.FirstFox, kulaRace.Limits, 2, kulaRace.MaxDuration, OpenedAt);
        KulaLobbyInPlay.Join(RacingExplorers.FirstFox, 1, OpenedAt.AddMinutes(1));
        KulaLobbyInPlay.Join(RacingExplorers.SecondFox, 1, OpenedAt.AddMinutes(1));
        KulaLobbyInPlay.Join(RacingExplorers.FirstOwl, 1, OpenedAt.AddMinutes(1));
        KulaLobbyInPlay.Join(RacingExplorers.SecondOwl, 1, OpenedAt.AddMinutes(1));
        var foxes = KulaLobbyInPlay.CreateTeam(RacingExplorers.FirstFox, "Lisice", OpenedAt.AddMinutes(2));
        KulaLobbyInPlay.JoinTeam(RacingExplorers.SecondFox, foxes.Id, OpenedAt.AddMinutes(2));
        var owls = KulaLobbyInPlay.CreateTeam(RacingExplorers.FirstOwl, "Sove", OpenedAt.AddMinutes(2));
        KulaLobbyInPlay.JoinTeam(RacingExplorers.SecondOwl, owls.Id, OpenedAt.AddMinutes(2));
        KulaLobbyInPlay.Start(RacingExplorers.FirstFox, OpenedAt.AddMinutes(3));
    }

    public static Lobby[] All => [WaitingTeamLobbyOpenedByExplorer, StartableLobbyOpenedBySixthExplorer, EmptyLobbyOpenedByEighthExplorer, ExpiredLobbyOpenedByEighthExplorer,
        ApatinLobbyInPlay, FinishedBecejLobby, BecejLobbyInPlayWithoutStoredRace, KulaLobbyInPlay];
}
