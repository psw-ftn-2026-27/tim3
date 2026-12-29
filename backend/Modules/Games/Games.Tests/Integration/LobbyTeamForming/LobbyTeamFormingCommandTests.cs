using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.LobbyTeamForming;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.LobbyTeamForming;

public class LobbyTeamFormingCommandTests : BaseIntegrationTest
{
    public LobbyTeamFormingCommandTests(GamesApiFactory factory) : base(factory) { }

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
    public async Task Made_team_is_stored_with_its_maker_in_it_and_its_id_is_returned()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var response = await client.PostAsJsonAsync($"/api/games/lobbies/{LobbySeed.WaitingTeamLobbyOpenedByExplorer.Id}/teams", new TeamNameDto("Risovi"), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var teamId = await response.Content.ReadFromJsonAsync<Guid>(JsonOptions);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var lobby = assertContext.Lobbies.Single(lobby => lobby.Id == LobbySeed.WaitingTeamLobbyOpenedByExplorer.Id);
        lobby.Teams.Should().ContainSingle(team => team.Id == teamId && team.Name == "Risovi");
        lobby.Members.Single(member => member.ExplorerId == WellKnownUsers.ThirdExplorer)
            .TeamId.Should().Be(teamId);
    }

    [Fact]
    public async Task Team_made_by_an_explorer_who_is_not_in_the_lobby_is_rejected_and_not_stored()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.NinthExplorer, "explorer");

        var response = await client.PostAsJsonAsync($"/api/games/lobbies/{LobbySeed.WaitingTeamLobbyOpenedByExplorer.Id}/teams", new TeamNameDto("Risovi"), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var lobby = assertContext.Lobbies.Single(lobby => lobby.Id == LobbySeed.WaitingTeamLobbyOpenedByExplorer.Id);
        lobby.Teams.Should().NotContain(team => team.Name == "Risovi");
    }

    [Fact]
    public async Task Making_a_team_in_a_missing_lobby_changes_nothing()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var lobbiesBefore = ReadLobbies(arrangeContext);

        var response = await client.PostAsJsonAsync($"/api/games/lobbies/{Guid.NewGuid()}/teams", new TeamNameDto("Risovi"), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        ReadLobbies(assertContext).Should().BeEquivalentTo(lobbiesBefore);
    }

    [Fact]
    public async Task Anonymous_user_cannot_make_a_team()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync($"/api/games/lobbies/{LobbySeed.WaitingTeamLobbyOpenedByExplorer.Id}/teams", new TeamNameDto("Risovi"), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_make_a_team()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsJsonAsync($"/api/games/lobbies/{LobbySeed.WaitingTeamLobbyOpenedByExplorer.Id}/teams", new TeamNameDto("Risovi"), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Explorer_who_joins_a_team_is_stored_in_it()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var response = await client.PostAsync($"/api/games/lobbies/{LobbySeed.WaitingTeamLobbyOpenedByExplorer.Id}/teams/{LobbySeed.EaglesMadeByFifthExplorer.Id}/join", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var lobby = assertContext.Lobbies.Single(lobby => lobby.Id == LobbySeed.WaitingTeamLobbyOpenedByExplorer.Id);
        lobby.Members.Single(member => member.ExplorerId == WellKnownUsers.ThirdExplorer)
            .TeamId.Should().Be(LobbySeed.EaglesMadeByFifthExplorer.Id);
    }

    [Fact]
    public async Task Joining_a_team_by_an_explorer_who_is_not_in_the_lobby_is_rejected_and_the_team_stays_the_same()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.NinthExplorer, "explorer");

        var response = await client.PostAsync($"/api/games/lobbies/{LobbySeed.WaitingTeamLobbyOpenedByExplorer.Id}/teams/{LobbySeed.EaglesMadeByFifthExplorer.Id}/join", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var lobby = assertContext.Lobbies.Single(lobby => lobby.Id == LobbySeed.WaitingTeamLobbyOpenedByExplorer.Id);
        lobby.Members.Should().ContainSingle(member => member.TeamId == LobbySeed.EaglesMadeByFifthExplorer.Id);
    }

    [Fact]
    public async Task Joining_a_team_in_a_missing_lobby_changes_nothing()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var lobbiesBefore = ReadLobbies(arrangeContext);

        var response = await client.PostAsync($"/api/games/lobbies/{Guid.NewGuid()}/teams/{LobbySeed.EaglesMadeByFifthExplorer.Id}/join", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        ReadLobbies(assertContext).Should().BeEquivalentTo(lobbiesBefore);
    }

    [Fact]
    public async Task Anonymous_user_cannot_join_a_team()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"/api/games/lobbies/{LobbySeed.WaitingTeamLobbyOpenedByExplorer.Id}/teams/{LobbySeed.EaglesMadeByFifthExplorer.Id}/join", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_join_a_team()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync($"/api/games/lobbies/{LobbySeed.WaitingTeamLobbyOpenedByExplorer.Id}/teams/{LobbySeed.EaglesMadeByFifthExplorer.Id}/join", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Explorer_who_leaves_a_team_is_stored_in_the_lobby_without_a_team()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.PostAsync($"/api/games/lobbies/{LobbySeed.WaitingTeamLobbyOpenedByExplorer.Id}/teams/leave", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var lobby = assertContext.Lobbies.Single(lobby => lobby.Id == LobbySeed.WaitingTeamLobbyOpenedByExplorer.Id);
        lobby.Members.Single(member => member.ExplorerId == WellKnownUsers.SecondExplorer)
            .TeamId.Should().BeNull();
    }

    [Fact]
    public async Task Leaving_a_team_in_a_missing_lobby_changes_nothing()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var lobbiesBefore = ReadLobbies(arrangeContext);

        var response = await client.PostAsync($"/api/games/lobbies/{Guid.NewGuid()}/teams/leave", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        ReadLobbies(assertContext).Should().BeEquivalentTo(lobbiesBefore);
    }

    [Fact]
    public async Task Leaving_a_team_by_an_explorer_without_one_is_rejected_and_changes_nothing()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var lobbiesBefore = ReadLobbies(arrangeContext);

        var response = await client.PostAsync($"/api/games/lobbies/{LobbySeed.WaitingTeamLobbyOpenedByExplorer.Id}/teams/leave", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        ReadLobbies(assertContext).Should().BeEquivalentTo(lobbiesBefore);
    }

    [Fact]
    public async Task Anonymous_user_cannot_leave_a_team()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"/api/games/lobbies/{LobbySeed.WaitingTeamLobbyOpenedByExplorer.Id}/teams/leave", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_leave_a_team()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync($"/api/games/lobbies/{LobbySeed.WaitingTeamLobbyOpenedByExplorer.Id}/teams/leave", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Team_renamed_by_its_maker_is_stored_with_the_new_name()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PutAsJsonAsync($"/api/games/lobbies/{LobbySeed.WaitingTeamLobbyOpenedByExplorer.Id}/teams/{LobbySeed.WolvesMadeByExplorer.Id}/name", new TeamNameDto("Risovi"), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var lobby = assertContext.Lobbies.Single(lobby => lobby.Id == LobbySeed.WaitingTeamLobbyOpenedByExplorer.Id);
        lobby.Teams.Single(team => team.Id == LobbySeed.WolvesMadeByExplorer.Id)
            .Name.Should().Be("Risovi");
    }

    [Fact]
    public async Task Renaming_by_a_member_who_did_not_make_the_team_is_rejected_and_the_name_stays()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.PutAsJsonAsync($"/api/games/lobbies/{LobbySeed.WaitingTeamLobbyOpenedByExplorer.Id}/teams/{LobbySeed.WolvesMadeByExplorer.Id}/name", new TeamNameDto("Risovi"), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var lobby = assertContext.Lobbies.Single(lobby => lobby.Id == LobbySeed.WaitingTeamLobbyOpenedByExplorer.Id);
        lobby.Teams.Single(team => team.Id == LobbySeed.WolvesMadeByExplorer.Id)
            .Name.Should().Be(LobbySeed.WolvesMadeByExplorer.Name);
    }

    [Fact]
    public async Task Renaming_a_team_in_a_missing_lobby_changes_nothing()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var lobbiesBefore = ReadLobbies(arrangeContext);

        var response = await client.PutAsJsonAsync($"/api/games/lobbies/{Guid.NewGuid()}/teams/{LobbySeed.WolvesMadeByExplorer.Id}/name", new TeamNameDto("Risovi"), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        ReadLobbies(assertContext).Should().BeEquivalentTo(lobbiesBefore);
    }

    [Fact]
    public async Task Anonymous_user_cannot_rename_a_team()
    {
        var client = Factory.CreateClient();

        var response = await client.PutAsJsonAsync($"/api/games/lobbies/{LobbySeed.WaitingTeamLobbyOpenedByExplorer.Id}/teams/{LobbySeed.WolvesMadeByExplorer.Id}/name", new TeamNameDto("Risovi"), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_rename_a_team()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PutAsJsonAsync($"/api/games/lobbies/{LobbySeed.WaitingTeamLobbyOpenedByExplorer.Id}/teams/{LobbySeed.WolvesMadeByExplorer.Id}/name", new TeamNameDto("Risovi"), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
