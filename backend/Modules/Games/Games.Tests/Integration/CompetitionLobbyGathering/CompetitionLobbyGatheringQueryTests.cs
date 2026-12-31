using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.CompetitionLobbyGathering;
using Games.Application.Competitions;
using Games.Application.ThematicChallenges;
using Games.Domain.Competitions;
using Games.Domain.Lobbies;
using Games.Tests.Integration.Seeds;
using Shared.Domain;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.CompetitionLobbyGathering;

public class CompetitionLobbyGatheringQueryTests : BaseIntegrationTest
{
    public CompetitionLobbyGatheringQueryTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Explorer_lists_only_active_competitions_with_the_state_of_their_lobby()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var activeIds = CompetitionSeed.All
            .Where(competition => competition.Status == CompetitionStatus.Active)
            .Select(competition => competition.Id);
        var teamRace = CompetitionSeed.ActiveTeamRaceWithLobby;

        var competitions = await client.GetFromJsonAsync<PageResult<ActiveCompetitionDto>>("/api/games/competitions/active", JsonOptions);

        competitions!.Items.Select(competition => competition.Id).Should().BeEquivalentTo(activeIds);
        competitions.Items.Should().ContainEquivalentOf(new ActiveCompetitionDto(teamRace.Id, teamRace.Details.Name, teamRace.Details.Description,
            teamRace.Type, teamRace.Details.ExperienceGained, teamRace.GatheringLocation.Latitude, teamRace.GatheringLocation.Longitude,
            LobbySeed.WaitingTeamLobbyOpenedByExplorer.Id, LobbyState.Waiting, null));
    }

    [Fact]
    public async Task Competition_whose_lobby_has_expired_is_listed_without_it_after_those_with_an_open_lobby()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var competitions = await client.GetFromJsonAsync<PageResult<ActiveCompetitionDto>>("/api/games/competitions/active", JsonOptions);

        var last = competitions!.Items.Last();
        last.Id.Should().Be(CompetitionSeed.ActiveTeamRace.Id);
        last.LobbyId.Should().BeNull();
        last.LobbyState.Should().BeNull();
    }

    [Fact]
    public async Task Competition_in_play_is_listed_with_the_lobby_of_its_last_finished_game()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var competitions = await client.GetFromJsonAsync<PageResult<ActiveCompetitionDto>>("/api/games/competitions/active", JsonOptions);

        var becejRace = competitions!.Items.Single(competition => competition.Id == CompetitionSeed.ActiveBecejRace.Id);
        becejRace.LobbyId.Should().Be(LobbySeed.BecejLobbyInPlayWithoutStoredRace.Id);
        becejRace.LobbyState.Should().Be(LobbyState.Playing);
        becejRace.LastFinishedLobbyId.Should().Be(LobbySeed.FinishedBecejLobby.Id);
    }

    [Fact]
    public async Task Lobby_page_shows_players_and_teams_with_their_names_and_the_competition_with_its_chain()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.NinthExplorer, "explorer");
        var seeded = LobbySeed.WaitingTeamLobbyOpenedByExplorer;
        var wolves = LobbySeed.WolvesMadeByExplorer;
        var eagles = LobbySeed.EaglesMadeByFifthExplorer;
        var gathering = SocialChallengeSeed.PublishedLobbyRaceChainGathering;

        var lobby = await client.GetFromJsonAsync<LobbyDto>($"/api/games/lobbies/{seeded.Id}", JsonOptions);

        lobby!.State.Should().Be(LobbyState.Waiting);
        lobby.SecondsLeft.Should().BePositive();
        lobby.HostId.Should().Be(WellKnownUsers.Explorer);
        lobby.HostName.Should().Be(DisplayNameStubSeed.Explorer.DisplayName);
        lobby.Players.Should().Equal(
            new LobbyPlayerDto(WellKnownUsers.Explorer, DisplayNameStubSeed.Explorer.DisplayName, wolves.Id),
            new LobbyPlayerDto(WellKnownUsers.SecondExplorer, DisplayNameStubSeed.SecondExplorer.DisplayName, wolves.Id),
            new LobbyPlayerDto(WellKnownUsers.ThirdExplorer, DisplayNameStubSeed.ThirdExplorer.DisplayName, null),
            new LobbyPlayerDto(WellKnownUsers.FifthExplorer, DisplayNameStubSeed.FifthExplorer.DisplayName, eagles.Id));
        lobby.Teams.Should().BeEquivalentTo([
            new LobbyTeamDto(wolves.Id, wolves.Name, WellKnownUsers.Explorer),
            new LobbyTeamDto(eagles.Id, eagles.Name, WellKnownUsers.FifthExplorer)]);
        lobby.Competition.Id.Should().Be(CompetitionSeed.ActiveTeamRaceWithLobby.Id);
        lobby.Competition.Chain.Should().Equal(new CompetitionChallengeDto(gathering.Id, ChainChallengeType.SocialChallenge,
            gathering.Name, gathering.Location!.Latitude, gathering.Location.Longitude));
    }

    [Fact]
    public async Task Missing_lobby_is_not_found()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync($"/api/games/lobbies/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Anonymous_user_cannot_list_active_competitions()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync("/api/games/competitions/active");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_list_active_competitions()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync("/api/games/competitions/active");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Anonymous_user_cannot_view_a_lobby()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync($"/api/games/lobbies/{LobbySeed.WaitingTeamLobbyOpenedByExplorer.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_view_a_lobby()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync($"/api/games/lobbies/{LobbySeed.WaitingTeamLobbyOpenedByExplorer.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
