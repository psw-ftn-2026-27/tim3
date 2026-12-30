using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Domain.Lobbies;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.CompetitionLobbyGathering;

public class CompetitionLobbyGatheringCommandTests : BaseIntegrationTest
{
    public CompetitionLobbyGatheringCommandTests(GamesApiFactory factory) : base(factory) { }

    // Everything a command could change in any lobby.
    private static object[] ReadLobbies(GamesDbContext context) => context.Lobbies.AsEnumerable()
        .Select(lobby => (object)new
        {
            lobby.Id,
            lobby.HostId,
            lobby.CountdownStartedAt,
            lobby.ClosedAt,
            Members = lobby.Members.Select(member => new { member.ExplorerId, member.TeamId }).ToList(),
            Teams = lobby.Teams.Select(team => new { team.Id, team.Name }).ToList()
        })
        .ToArray();

    [Fact]
    public async Task Opened_lobby_is_stored_as_waiting_and_its_id_is_returned()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.NinthExplorer, "explorer");

        var response = await client.PostAsync($"/api/games/competitions/{CompetitionSeed.ActiveTeamRace.Id}/lobbies", null);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var lobbyId = await response.Content.ReadFromJsonAsync<Guid>(JsonOptions);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var lobby = assertContext.Lobbies.Single(lobby => lobby.Id == lobbyId);
        lobby.CompetitionId.Should().Be(CompetitionSeed.ActiveTeamRace.Id);
        lobby.HostId.Should().Be(WellKnownUsers.NinthExplorer);
        lobby.StateAt(DateTime.UtcNow).Should().Be(LobbyState.Waiting);
    }

    [Fact]
    public async Task Second_lobby_of_the_same_competition_is_rejected_and_not_stored()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.NinthExplorer, "explorer");
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var lobbyCountBefore = arrangeContext.Lobbies.Count();

        var response = await client.PostAsync($"/api/games/competitions/{CompetitionSeed.ActiveTeamRaceWithLobby.Id}/lobbies", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.Lobbies.Count().Should().Be(lobbyCountBefore);
    }

    [Fact]
    public async Task Lobby_of_a_missing_competition_is_rejected_and_not_stored()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.NinthExplorer, "explorer");
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var lobbyCountBefore = arrangeContext.Lobbies.Count();

        var response = await client.PostAsync($"/api/games/competitions/{Guid.NewGuid()}/lobbies", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.Lobbies.Count().Should().Be(lobbyCountBefore);
    }

    [Fact]
    public async Task Anonymous_user_cannot_open_a_lobby()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"/api/games/competitions/{CompetitionSeed.ActiveTeamRace.Id}/lobbies", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_open_a_lobby()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync($"/api/games/competitions/{CompetitionSeed.ActiveTeamRace.Id}/lobbies", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Explorer_at_the_gathering_location_is_stored_in_the_lobby_after_joining()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.NinthExplorer, "explorer");

        var response = await client.PostAsync($"/api/games/lobbies/{LobbySeed.EmptyLobbyOpenedByEighthExplorer.Id}/join", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var lobby = assertContext.Lobbies.Single(lobby => lobby.Id == LobbySeed.EmptyLobbyOpenedByEighthExplorer.Id);
        lobby.Members.Should().ContainSingle(member => member.ExplorerId == WellKnownUsers.NinthExplorer);
    }

    [Fact]
    public async Task Joining_with_a_stale_position_is_rejected_and_the_explorer_is_not_stored_in_the_lobby()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.FourthExplorer, "explorer");

        var response = await client.PostAsync($"/api/games/lobbies/{LobbySeed.EmptyLobbyOpenedByEighthExplorer.Id}/join", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var lobby = assertContext.Lobbies.Single(lobby => lobby.Id == LobbySeed.EmptyLobbyOpenedByEighthExplorer.Id);
        lobby.Members.Should().BeEmpty();
    }

    [Fact]
    public async Task Joining_a_missing_lobby_changes_nothing()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.NinthExplorer, "explorer");
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var lobbiesBefore = ReadLobbies(arrangeContext);

        var response = await client.PostAsync($"/api/games/lobbies/{Guid.NewGuid()}/join", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        ReadLobbies(assertContext).Should().BeEquivalentTo(lobbiesBefore);
    }

    [Fact]
    public async Task Anonymous_user_cannot_join_a_lobby()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"/api/games/lobbies/{LobbySeed.EmptyLobbyOpenedByEighthExplorer.Id}/join", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_join_a_lobby()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync($"/api/games/lobbies/{LobbySeed.EmptyLobbyOpenedByEighthExplorer.Id}/join", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Explorer_who_leaves_is_no_longer_stored_in_the_lobby()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.PostAsync($"/api/games/lobbies/{LobbySeed.WaitingTeamLobbyOpenedByExplorer.Id}/leave", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var lobby = assertContext.Lobbies.Single(lobby => lobby.Id == LobbySeed.WaitingTeamLobbyOpenedByExplorer.Id);
        lobby.Members.Should().NotContain(member => member.ExplorerId == WellKnownUsers.SecondExplorer);
        lobby.Members.Should().HaveCount(LobbySeed.WaitingTeamLobbyOpenedByExplorer.Members.Count - 1);
    }

    [Fact]
    public async Task Leaving_a_lobby_the_explorer_is_not_in_is_rejected_and_its_members_stay()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.NinthExplorer, "explorer");

        var response = await client.PostAsync($"/api/games/lobbies/{LobbySeed.WaitingTeamLobbyOpenedByExplorer.Id}/leave", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var lobby = assertContext.Lobbies.Single(lobby => lobby.Id == LobbySeed.WaitingTeamLobbyOpenedByExplorer.Id);
        lobby.Members.Should().HaveCount(LobbySeed.WaitingTeamLobbyOpenedByExplorer.Members.Count);
    }

    [Fact]
    public async Task Leaving_a_missing_lobby_changes_nothing()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var lobbiesBefore = ReadLobbies(arrangeContext);

        var response = await client.PostAsync($"/api/games/lobbies/{Guid.NewGuid()}/leave", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        ReadLobbies(assertContext).Should().BeEquivalentTo(lobbiesBefore);
    }

    [Fact]
    public async Task Anonymous_user_cannot_leave_a_lobby()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"/api/games/lobbies/{LobbySeed.WaitingTeamLobbyOpenedByExplorer.Id}/leave", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_leave_a_lobby()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync($"/api/games/lobbies/{LobbySeed.WaitingTeamLobbyOpenedByExplorer.Id}/leave", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Lobby_started_by_its_host_is_stored_in_the_countdown()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SixthExplorer, "explorer");

        var response = await client.PostAsync($"/api/games/lobbies/{LobbySeed.StartableLobbyOpenedBySixthExplorer.Id}/start", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var lobby = assertContext.Lobbies.Single(lobby => lobby.Id == LobbySeed.StartableLobbyOpenedBySixthExplorer.Id);
        lobby.StateAt(DateTime.UtcNow).Should().Be(LobbyState.Countdown);
    }

    [Fact]
    public async Task Starting_by_a_player_who_does_not_host_is_rejected_and_the_lobby_keeps_waiting()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SeventhExplorer, "explorer");

        var response = await client.PostAsync($"/api/games/lobbies/{LobbySeed.StartableLobbyOpenedBySixthExplorer.Id}/start", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var lobby = assertContext.Lobbies.Single(lobby => lobby.Id == LobbySeed.StartableLobbyOpenedBySixthExplorer.Id);
        lobby.CountdownStartedAt.Should().BeNull();
    }

    [Fact]
    public async Task Starting_a_missing_lobby_changes_nothing()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SixthExplorer, "explorer");
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var lobbiesBefore = ReadLobbies(arrangeContext);

        var response = await client.PostAsync($"/api/games/lobbies/{Guid.NewGuid()}/start", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        ReadLobbies(assertContext).Should().BeEquivalentTo(lobbiesBefore);
    }

    [Fact]
    public async Task Anonymous_user_cannot_start_a_lobby()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"/api/games/lobbies/{LobbySeed.StartableLobbyOpenedBySixthExplorer.Id}/start", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_start_a_lobby()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync($"/api/games/lobbies/{LobbySeed.StartableLobbyOpenedBySixthExplorer.Id}/start", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Empty_lobby_closed_by_its_opener_is_stored_as_closed()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.EighthExplorer, "explorer");

        var response = await client.PostAsync($"/api/games/lobbies/{LobbySeed.EmptyLobbyOpenedByEighthExplorer.Id}/close", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var lobby = assertContext.Lobbies.Single(lobby => lobby.Id == LobbySeed.EmptyLobbyOpenedByEighthExplorer.Id);
        lobby.StateAt(DateTime.UtcNow).Should().Be(LobbyState.Closed);
    }

    [Fact]
    public async Task Closing_by_an_explorer_who_did_not_open_the_lobby_is_rejected_and_it_stays_open()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.NinthExplorer, "explorer");

        var response = await client.PostAsync($"/api/games/lobbies/{LobbySeed.EmptyLobbyOpenedByEighthExplorer.Id}/close", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var lobby = assertContext.Lobbies.Single(lobby => lobby.Id == LobbySeed.EmptyLobbyOpenedByEighthExplorer.Id);
        lobby.ClosedAt.Should().BeNull();
    }

    [Fact]
    public async Task Closing_a_missing_lobby_changes_nothing()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.EighthExplorer, "explorer");
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var lobbiesBefore = ReadLobbies(arrangeContext);

        var response = await client.PostAsync($"/api/games/lobbies/{Guid.NewGuid()}/close", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        ReadLobbies(assertContext).Should().BeEquivalentTo(lobbiesBefore);
    }

    [Fact]
    public async Task Anonymous_user_cannot_close_a_lobby()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"/api/games/lobbies/{LobbySeed.EmptyLobbyOpenedByEighthExplorer.Id}/close", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_close_a_lobby()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync($"/api/games/lobbies/{LobbySeed.EmptyLobbyOpenedByEighthExplorer.Id}/close", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
