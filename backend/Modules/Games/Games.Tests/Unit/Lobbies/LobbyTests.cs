using FluentAssertions;
using Games.Domain.Competitions;
using Games.Domain.Lobbies;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.Lobbies;

public class LobbyTests
{
    private const int MaxPlayers = 3;
    private const int MaxTeams = 3;
    private const int MinTeamSize = 2;
    private const int MaxTeamSize = 3;
    private static readonly TimeSpan MaxDuration = TimeSpan.FromHours(1);
    private static readonly DateTime OpenedAt = new(2026, 12, 29, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Now = OpenedAt.AddMinutes(10);
    private static readonly Guid Ana = Guid.NewGuid();
    private static readonly Guid Boris = Guid.NewGuid();
    private static readonly Guid Ceca = Guid.NewGuid();
    private static readonly Guid Dejan = Guid.NewGuid();
    private static readonly Guid Ema = Guid.NewGuid();

    private static Lobby CreateIndividualLobby(Guid openedBy, params Guid[] players)
    {
        var lobby = new Lobby(Guid.NewGuid(), 1, openedBy, new ParticipantLimits(MaxPlayers, null), null, MaxDuration, OpenedAt);
        JoinInOrder(lobby, players);
        return lobby;
    }

    private static Lobby CreateTeamLobby(Guid openedBy, params Guid[] players)
    {
        var lobby = new Lobby(Guid.NewGuid(), 1, openedBy, new ParticipantLimits(MaxTeams, MaxTeamSize), MinTeamSize, MaxDuration, OpenedAt);
        JoinInOrder(lobby, players);
        return lobby;
    }

    private static void JoinInOrder(Lobby lobby, Guid[] players)
    {
        for (var i = 0; i < players.Length; i++)
        {
            lobby.Join(players[i], 1, OpenedAt.AddSeconds(i + 1));
        }
    }

    // Ana and Boris in one team, Ceca and Dejan in the other, and Ana hosts.
    private static Lobby CreateLobbyWithTwoCompleteTeams(params Guid[] playersWithoutTeam)
    {
        var lobby = CreateTeamLobby(Ana, [Ana, Boris, Ceca, Dejan, .. playersWithoutTeam]);
        var wolves = lobby.CreateTeam(Ana, "Vukovi", Now);
        lobby.JoinTeam(Boris, wolves.Id, Now);
        var eagles = lobby.CreateTeam(Ceca, "Orlovi", Now);
        lobby.JoinTeam(Dejan, eagles.Id, Now);
        return lobby;
    }

    private static Lobby CreateLobbyInPlay()
    {
        var lobby = CreateIndividualLobby(Ana, Ana, Boris);
        lobby.Start(Ana, Now - Lobby.CountdownDuration);
        return lobby;
    }

    [Fact]
    public void Full_lobby_of_an_individual_competition_accepts_no_new_players()
    {
        var lobby = CreateIndividualLobby(Ana, Ana, Boris, Ceca);

        var joining = () => lobby.Join(Dejan, 1, Now);

        joining.Should().Throw<DomainException>();
        lobby.Members.Should().HaveCount(MaxPlayers);
    }

    [Fact]
    public void Lobby_of_a_team_competition_with_players_for_every_team_accepts_no_new_players()
    {
        var players = Enumerable.Range(0, MaxTeams * MaxTeamSize).Select(_ => Guid.NewGuid()).ToArray();
        var lobby = CreateTeamLobby(Ana, players);

        var joining = () => lobby.Join(Ana, 1, Now);

        joining.Should().Throw<DomainException>();
        lobby.Members.Should().HaveCount(MaxTeams * MaxTeamSize);
    }

    [Fact]
    public void Lobby_with_the_largest_number_of_teams_accepts_new_players_while_the_teams_have_room()
    {
        var lobby = CreateTeamLobby(Ana, Ana, Boris, Ceca);
        lobby.CreateTeam(Ana, "Vukovi", Now);
        lobby.CreateTeam(Boris, "Orlovi", Now);
        lobby.CreateTeam(Ceca, "Risovi", Now);

        lobby.Join(Dejan, 1, Now);

        lobby.Members.Should().ContainSingle(member => member.ExplorerId == Dejan);
    }

    [Fact]
    public void Lobby_with_the_largest_number_of_teams_accepts_no_new_team()
    {
        var lobby = CreateTeamLobby(Ana, Ana, Boris, Ceca, Dejan);
        lobby.CreateTeam(Ana, "Vukovi", Now);
        lobby.CreateTeam(Boris, "Orlovi", Now);
        lobby.CreateTeam(Ceca, "Risovi", Now);

        var making = () => lobby.CreateTeam(Dejan, "Sokolovi", Now);

        making.Should().Throw<DomainException>();
        lobby.Teams.Should().HaveCount(MaxTeams);
    }

    [Fact]
    public void Only_member_of_a_team_replaces_it_with_a_new_one_in_a_lobby_with_the_largest_number_of_teams()
    {
        var lobby = CreateTeamLobby(Ana, Ana, Boris, Ceca);
        var wolves = lobby.CreateTeam(Ana, "Vukovi", Now);
        lobby.CreateTeam(Boris, "Orlovi", Now);
        lobby.CreateTeam(Ceca, "Risovi", Now);

        var falcons = lobby.CreateTeam(Ana, "Sokolovi", Now);

        lobby.Teams.Should().HaveCount(MaxTeams).And.Contain(falcons).And.NotContain(wolves);
    }

    [Fact]
    public void Nobody_joins_once_the_game_has_begun()
    {
        var lobby = CreateLobbyInPlay();

        var joining = () => lobby.Join(Ceca, 1, Now);

        joining.Should().Throw<DomainException>();
    }

    [Fact]
    public void Nobody_leaves_once_the_game_has_begun()
    {
        var lobby = CreateLobbyInPlay();

        var leaving = () => lobby.Leave(Boris, Now);

        leaving.Should().Throw<DomainException>();
        lobby.Members.Should().HaveCount(2);
    }

    [Fact]
    public void Nobody_leaves_a_team_once_the_game_has_begun()
    {
        var lobby = CreateLobbyWithTwoCompleteTeams();
        lobby.Start(Ana, Now);

        var leaving = () => lobby.LeaveTeam(Boris, Now + Lobby.CountdownDuration);

        leaving.Should().Throw<DomainException>();
    }

    [Fact]
    public void Nobody_changes_teams_once_the_game_has_begun()
    {
        var lobby = CreateLobbyWithTwoCompleteTeams();
        var eagles = lobby.Teams.Single(team => team.Name == "Orlovi");
        lobby.Start(Ana, Now);

        var joining = () => lobby.JoinTeam(Boris, eagles.Id, Now + Lobby.CountdownDuration);

        joining.Should().Throw<DomainException>();
    }

    [Fact]
    public void Nobody_makes_a_team_once_the_game_has_begun()
    {
        var lobby = CreateLobbyWithTwoCompleteTeams();
        lobby.Start(Ana, Now);

        var making = () => lobby.CreateTeam(Boris, "Risovi", Now + Lobby.CountdownDuration);

        making.Should().Throw<DomainException>();
        lobby.Teams.Should().HaveCount(2);
    }

    [Fact]
    public void Explorer_who_moves_to_another_team_leaves_the_previous_one()
    {
        var lobby = CreateLobbyWithTwoCompleteTeams();
        var eagles = lobby.Teams.Single(team => team.Name == "Orlovi");

        lobby.JoinTeam(Boris, eagles.Id, Now);

        lobby.Members.Single(member => member.ExplorerId == Boris).TeamId.Should().Be(eagles.Id);
        lobby.Teams.Should().HaveCount(2);
    }

    [Fact]
    public void Team_left_by_its_last_member_disappears()
    {
        var lobby = CreateTeamLobby(Ana, Ana, Boris);
        lobby.CreateTeam(Ana, "Vukovi", Now);
        var eagles = lobby.CreateTeam(Boris, "Orlovi", Now);

        lobby.JoinTeam(Ana, eagles.Id, Now);

        lobby.Teams.Should().Equal(eagles);
    }

    [Fact]
    public void Full_team_accepts_no_new_members()
    {
        var lobby = CreateLobbyWithTwoCompleteTeams(Ema);
        var wolves = lobby.Teams.Single(team => team.Name == "Vukovi");
        lobby.JoinTeam(Ema, wolves.Id, Now);

        var joining = () => lobby.JoinTeam(Ceca, wolves.Id, Now);

        joining.Should().Throw<DomainException>();
        lobby.Members.Count(member => member.TeamId == wolves.Id).Should().Be(MaxTeamSize);
    }

    [Fact]
    public void Individual_competition_has_no_teams()
    {
        var lobby = CreateIndividualLobby(Ana, Ana, Boris);

        var making = () => lobby.CreateTeam(Ana, "Vukovi", Now);

        making.Should().Throw<DomainException>();
    }

    [Fact]
    public void Host_starts_the_countdown_when_enough_players_have_joined()
    {
        var lobby = CreateIndividualLobby(Ana, Ana, Boris);

        lobby.Start(Ana, Now);

        lobby.StateAt(Now).Should().Be(LobbyState.Countdown);
    }

    [Fact]
    public void Player_who_does_not_host_the_lobby_cannot_start_it()
    {
        var lobby = CreateIndividualLobby(Ana, Ana, Boris);

        var starting = () => lobby.Start(Boris, Now);

        starting.Should().Throw<DomainException>();
        lobby.StateAt(Now).Should().Be(LobbyState.Waiting);
    }

    [Fact]
    public void Lobby_with_a_single_player_cannot_be_started()
    {
        var lobby = CreateIndividualLobby(Ana, Ana);

        var starting = () => lobby.Start(Ana, Now);

        starting.Should().Throw<DomainException>();
    }

    [Fact]
    public void Lobby_with_a_single_team_cannot_be_started()
    {
        var lobby = CreateTeamLobby(Ana, Ana, Boris);
        var wolves = lobby.CreateTeam(Ana, "Vukovi", Now);
        lobby.JoinTeam(Boris, wolves.Id, Now);

        var starting = () => lobby.Start(Ana, Now);

        starting.Should().Throw<DomainException>();
    }

    [Fact]
    public void Lobby_with_an_incomplete_team_cannot_be_started()
    {
        var lobby = CreateLobbyWithTwoCompleteTeams(Ema);
        lobby.CreateTeam(Ema, "Risovi", Now);

        var starting = () => lobby.Start(Ana, Now);

        starting.Should().Throw<DomainException>();
    }

    [Fact]
    public void Lobby_with_two_complete_teams_is_started()
    {
        var lobby = CreateLobbyWithTwoCompleteTeams();

        lobby.Start(Ana, Now);

        lobby.StateAt(Now).Should().Be(LobbyState.Countdown);
    }

    [Fact]
    public void Hosting_passes_to_the_first_who_joined_when_the_host_leaves()
    {
        var lobby = CreateIndividualLobby(Ana, Boris, Ana, Ceca);

        lobby.Leave(Ana, Now);

        lobby.HostId.Should().Be(Boris);
    }

    [Fact]
    public void Hosting_stays_with_an_absent_opener_until_the_lobby_can_be_started()
    {
        var lobby = CreateIndividualLobby(Ana);

        lobby.Join(Boris, 1, Now);

        lobby.HostId.Should().Be(Ana);
    }

    [Fact]
    public void Hosting_passes_to_the_first_who_joined_when_the_lobby_can_be_started_and_the_host_is_absent()
    {
        var lobby = CreateIndividualLobby(Ana, Boris);

        lobby.Join(Ceca, 1, Now);

        lobby.HostId.Should().Be(Boris);
    }

    [Fact]
    public void Hosting_passes_to_the_first_who_joined_when_the_last_team_is_completed_and_the_host_is_absent()
    {
        var lobby = CreateTeamLobby(Ema, Ana, Boris, Ceca, Dejan);
        var wolves = lobby.CreateTeam(Boris, "Vukovi", Now);
        lobby.JoinTeam(Ana, wolves.Id, Now);
        var eagles = lobby.CreateTeam(Ceca, "Orlovi", Now);

        lobby.JoinTeam(Dejan, eagles.Id, Now);

        lobby.HostId.Should().Be(Ana);
    }

    [Fact]
    public void Lobby_waits_until_its_deadline()
    {
        var lobby = CreateIndividualLobby(Ana, Ana, Boris);

        var state = lobby.StateAt(OpenedAt + Lobby.StartDeadline - TimeSpan.FromSeconds(1));

        state.Should().Be(LobbyState.Waiting);
    }

    [Fact]
    public void Lobby_not_started_by_its_deadline_is_closed()
    {
        var lobby = CreateIndividualLobby(Ana, Ana, Boris);

        var state = lobby.StateAt(OpenedAt + Lobby.StartDeadline);

        state.Should().Be(LobbyState.Closed);
    }

    [Fact]
    public void Lobby_left_by_everybody_is_closed()
    {
        var lobby = CreateIndividualLobby(Ana, Ana);

        lobby.Leave(Ana, Now);

        lobby.StateAt(Now).Should().Be(LobbyState.Closed);
    }

    [Fact]
    public void Empty_lobby_is_closed_by_the_explorer_who_opened_it()
    {
        var lobby = CreateIndividualLobby(Ana);

        lobby.Close(Ana, Now);

        lobby.StateAt(Now).Should().Be(LobbyState.Closed);
    }

    [Fact]
    public void Lobby_with_somebody_in_it_cannot_be_closed()
    {
        var lobby = CreateIndividualLobby(Ana, Boris);

        var closing = () => lobby.Close(Ana, Now);

        closing.Should().Throw<DomainException>();
        lobby.StateAt(Now).Should().Be(LobbyState.Waiting);
    }

    [Fact]
    public void Game_begins_when_the_countdown_runs_out()
    {
        var lobby = CreateIndividualLobby(Ana, Ana, Boris);
        lobby.Start(Ana, Now);

        var state = lobby.StateAt(Now + Lobby.CountdownDuration);

        state.Should().Be(LobbyState.Playing);
    }

    [Fact]
    public void Game_is_over_after_its_longest_duration()
    {
        var lobby = CreateIndividualLobby(Ana, Ana, Boris);
        lobby.Start(Ana, Now);

        var state = lobby.StateAt(Now + Lobby.CountdownDuration + MaxDuration);

        state.Should().Be(LobbyState.Closed);
    }

    [Fact]
    public void Leaving_that_breaks_the_start_conditions_stops_the_countdown()
    {
        var lobby = CreateIndividualLobby(Ana, Ana, Boris);
        lobby.Start(Ana, Now);

        lobby.Leave(Boris, Now.AddSeconds(5));

        lobby.StateAt(Now.AddSeconds(5)).Should().Be(LobbyState.Waiting);
    }

    [Fact]
    public void Leaving_a_team_that_becomes_incomplete_stops_the_countdown()
    {
        var lobby = CreateLobbyWithTwoCompleteTeams();
        lobby.Start(Ana, Now);

        lobby.LeaveTeam(Dejan, Now.AddSeconds(5));

        lobby.StateAt(Now.AddSeconds(5)).Should().Be(LobbyState.Waiting);
    }

    [Fact]
    public void Leaving_that_keeps_the_start_conditions_does_not_stop_the_countdown()
    {
        var lobby = CreateIndividualLobby(Ana, Ana, Boris, Ceca);
        lobby.Start(Ana, Now);

        lobby.Leave(Ceca, Now.AddSeconds(5));

        lobby.StateAt(Now.AddSeconds(5)).Should().Be(LobbyState.Countdown);
    }

    [Fact]
    public void Time_left_counts_down_to_the_deadline_while_the_lobby_waits()
    {
        var lobby = CreateIndividualLobby(Ana);

        var timeLeft = lobby.TimeLeftAt(OpenedAt.AddMinutes(20));

        timeLeft.Should().Be(TimeSpan.FromMinutes(70));
    }

    [Fact]
    public void Time_left_counts_down_to_the_game_during_the_countdown()
    {
        var lobby = CreateIndividualLobby(Ana, Ana, Boris);
        lobby.Start(Ana, Now);

        var timeLeft = lobby.TimeLeftAt(Now.AddSeconds(10));

        timeLeft.Should().Be(TimeSpan.FromSeconds(20));
    }

    [Fact]
    public void Explorer_who_made_the_team_renames_it()
    {
        var lobby = CreateTeamLobby(Ana, Ana);
        var team = lobby.CreateTeam(Ana, "Vukovi", Now);

        lobby.RenameTeam(Ana, team.Id, "Risovi", Now);

        team.Name.Should().Be("Risovi");
    }

    [Fact]
    public void Team_member_who_did_not_make_the_team_cannot_rename_it()
    {
        var lobby = CreateTeamLobby(Ana, Ana, Boris);
        var team = lobby.CreateTeam(Ana, "Vukovi", Now);
        lobby.JoinTeam(Boris, team.Id, Now);

        var renaming = () => lobby.RenameTeam(Boris, team.Id, "Risovi", Now);

        renaming.Should().Throw<DomainException>();
        team.Name.Should().Be("Vukovi");
    }

    [Fact]
    public void Team_requires_a_name()
    {
        var lobby = CreateTeamLobby(Ana, Ana);

        var making = () => lobby.CreateTeam(Ana, " ", Now);

        making.Should().Throw<DomainException>();
        lobby.Teams.Should().BeEmpty();
    }

    [Fact]
    public void Team_name_longer_than_the_limit_is_rejected()
    {
        var lobby = CreateTeamLobby(Ana, Ana);

        var making = () => lobby.CreateTeam(Ana, new string('V', LobbyTeam.MaxNameLength + 1), Now);

        making.Should().Throw<DomainException>();
        lobby.Teams.Should().BeEmpty();
    }

    [Theory]
    [InlineData("Vukovi")]
    [InlineData(" vukovi ")]
    public void Second_team_with_the_same_name_cannot_be_made_in_a_lobby(string name)
    {
        var lobby = CreateTeamLobby(Ana, Ana, Boris);
        lobby.CreateTeam(Ana, "Vukovi", Now);

        var making = () => lobby.CreateTeam(Boris, name, Now);

        making.Should().Throw<DomainException>();
        lobby.Teams.Should().ContainSingle();
    }

    [Fact]
    public void Team_cannot_take_the_name_of_another_team_in_the_lobby()
    {
        var lobby = CreateLobbyWithTwoCompleteTeams();
        var eagles = lobby.Teams.Single(team => team.Name == "Orlovi");

        var renaming = () => lobby.RenameTeam(Ceca, eagles.Id, "Vukovi", Now);

        renaming.Should().Throw<DomainException>();
        eagles.Name.Should().Be("Orlovi");
    }

    [Fact]
    public void Team_changes_only_the_case_of_its_own_name()
    {
        var lobby = CreateLobbyWithTwoCompleteTeams();
        var wolves = lobby.Teams.Single(team => team.Name == "Vukovi");

        lobby.RenameTeam(Ana, wolves.Id, "VUKOVI", Now);

        wolves.Name.Should().Be("VUKOVI");
    }

    [Fact]
    public void Team_cannot_be_renamed_once_the_game_has_begun()
    {
        var lobby = CreateLobbyWithTwoCompleteTeams();
        var wolves = lobby.Teams.Single(team => team.Name == "Vukovi");
        lobby.Start(Ana, Now);

        var renaming = () => lobby.RenameTeam(Ana, wolves.Id, "Risovi", Now + Lobby.CountdownDuration);

        renaming.Should().Throw<DomainException>();
        wolves.Name.Should().Be("Vukovi");
    }

    [Fact]
    public void Explorer_who_made_the_team_and_left_it_cannot_rename_it()
    {
        var lobby = CreateLobbyWithTwoCompleteTeams();
        var wolves = lobby.Teams.Single(team => team.Name == "Vukovi");
        lobby.LeaveTeam(Ana, Now);

        var renaming = () => lobby.RenameTeam(Ana, wolves.Id, "Risovi", Now);

        renaming.Should().Throw<DomainException>();
        wolves.Name.Should().Be("Vukovi");
    }

    [Fact]
    public void Players_without_a_team_are_spread_over_the_smallest_teams_when_the_countdown_starts()
    {
        var filip = Guid.NewGuid();
        var lobby = CreateLobbyWithTwoCompleteTeams(Ema, filip);

        lobby.Start(Ana, Now);

        lobby.Members.Should().OnlyContain(member => member.TeamId != null);
        lobby.Members.GroupBy(member => member.TeamId).Should().OnlyContain(team => team.Count() == MaxTeamSize);
    }

    [Fact]
    public void Player_without_a_team_completes_a_team_so_the_countdown_starts()
    {
        var lobby = CreateTeamLobby(Ana, Ana, Boris, Ceca, Dejan);
        var wolves = lobby.CreateTeam(Ana, "Vukovi", Now);
        lobby.JoinTeam(Boris, wolves.Id, Now);
        var eagles = lobby.CreateTeam(Ceca, "Orlovi", Now);

        lobby.Start(Ana, Now);

        lobby.StateAt(Now).Should().Be(LobbyState.Countdown);
        lobby.Members.Single(member => member.ExplorerId == Dejan).TeamId.Should().Be(eagles.Id);
    }

    [Fact]
    public void Player_who_joins_during_the_countdown_is_placed_in_a_team()
    {
        var lobby = CreateLobbyWithTwoCompleteTeams();
        lobby.Start(Ana, Now);

        lobby.Join(Ema, 1, Now.AddSeconds(5));

        lobby.Members.Single(member => member.ExplorerId == Ema).TeamId.Should().NotBeNull();
        lobby.StateAt(Now.AddSeconds(5)).Should().Be(LobbyState.Countdown);
    }

    [Fact]
    public void Player_who_joins_a_waiting_lobby_chooses_the_team_alone()
    {
        var lobby = CreateLobbyWithTwoCompleteTeams();

        lobby.Join(Ema, 1, Now);

        lobby.Members.Single(member => member.ExplorerId == Ema).TeamId.Should().BeNull();
    }

    [Fact]
    public void Player_left_without_a_place_in_the_teams_does_not_stop_the_game_and_takes_no_part_in_it()
    {
        var filip = Guid.NewGuid();
        var goran = Guid.NewGuid();
        var lobby = CreateLobbyWithTwoCompleteTeams(Ema, filip, goran);
        lobby.Start(Ana, Now);

        var gameBegins = Now + Lobby.CountdownDuration;

        lobby.StateAt(gameBegins).Should().Be(LobbyState.Playing);
        lobby.Members.Single(member => member.ExplorerId == goran).TeamId.Should().BeNull();
        lobby.Occupies(goran, gameBegins).Should().BeFalse();
        lobby.Occupies(Ema, gameBegins).Should().BeTrue();
    }

    [Fact]
    public void Player_of_an_individual_game_is_occupied_until_it_is_over()
    {
        var lobby = CreateIndividualLobby(Ana, Ana, Boris);
        lobby.Start(Ana, Now);
        var gameBegins = Now + Lobby.CountdownDuration;

        lobby.Occupies(Ana, gameBegins).Should().BeTrue();
        lobby.Occupies(Ana, gameBegins + MaxDuration).Should().BeFalse();
    }
}
