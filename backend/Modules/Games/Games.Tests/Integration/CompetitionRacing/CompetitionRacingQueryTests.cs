using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.CompetitionRacing;
using Games.Application.LocationChallengeSolving;
using Games.Application.SocialChallengePlaying;
using Games.Domain.Races;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.CompetitionRacing;

public class CompetitionRacingQueryTests : BaseIntegrationTest
{
    public CompetitionRacingQueryTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Race_page_shows_the_participants_before_the_first_action_in_the_game_and_stores_nothing()
    {
        var client = Factory.CreateClientFor(RacingExplorers.YesterdaysWinner, "explorer");
        var lobbyId = LobbySeed.BecejLobbyInPlayWithoutStoredRace.Id;

        var race = await client.GetFromJsonAsync<RaceDto>($"/api/games/lobbies/{lobbyId}/race", JsonOptions);

        race!.State.Should().Be(RaceState.Playing);
        race.SecondsLeft.Should().BePositive();
        race.IsCompeting.Should().BeTrue();
        race.Participants.Should().Equal(
            new RaceParticipantDto(RacingExplorers.YesterdaysLoser, DisplayNameStubSeed.YesterdaysLoser.DisplayName, false, null, 0, null),
            new RaceParticipantDto(RacingExplorers.YesterdaysWinner, DisplayNameStubSeed.YesterdaysWinner.DisplayName, true, null, 0, null));
        race.Challenges.Should().ContainSingle(challenge =>
            challenge.Id == LocationChallengeSeed.BecejRaceChainHiddenLocks.Id && !challenge.IsSolved);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.Races.Any(stored => stored.LobbyId == lobbyId).Should().BeFalse();
    }

    [Fact]
    public async Task Race_page_of_a_finished_game_shows_the_final_standings_and_the_explorers_experience()
    {
        var client = Factory.CreateClientFor(RacingExplorers.YesterdaysWinner, "explorer");

        var race = await client.GetFromJsonAsync<RaceDto>($"/api/games/lobbies/{LobbySeed.FinishedBecejLobby.Id}/race", JsonOptions);

        race!.State.Should().Be(RaceState.Closed);
        race.SecondsLeft.Should().BeNull();
        race.IsCompeting.Should().BeFalse();
        race.ExperienceGained.Should().Be(CompetitionSeed.ActiveBecejRace.Details.ExperienceGained);
        race.Participants.Select(participant => (participant.Id, participant.Place, participant.SolvedCount)).Should().Equal(
            (RacingExplorers.YesterdaysWinner, 1, 1),
            (RacingExplorers.YesterdaysLoser, null, 0));
    }

    [Fact]
    public async Task Race_page_of_a_team_competition_lists_teams_by_their_names()
    {
        var client = Factory.CreateClientFor(RacingExplorers.SecondFox, "explorer");

        var race = await client.GetFromJsonAsync<RaceDto>($"/api/games/lobbies/{LobbySeed.KulaLobbyInPlay.Id}/race", JsonOptions);

        race!.Participants.Select(participant => (participant.Name, participant.IsMine)).Should().Equal(("Lisice", true), ("Sove", false));
    }

    [Fact]
    public async Task Race_page_of_a_lobby_whose_game_has_not_begun_is_rejected()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync($"/api/games/lobbies/{LobbySeed.WaitingTeamLobbyOpenedByExplorer.Id}/race");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Anonymous_user_cannot_view_a_race()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync($"/api/games/lobbies/{LobbySeed.ApatinLobbyInPlay.Id}/race");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_view_a_race()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync($"/api/games/lobbies/{LobbySeed.ApatinLobbyInPlay.Id}/race");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Location_challenge_in_a_race_is_viewed_with_the_explorers_participation_in_that_game()
    {
        var client = Factory.CreateClientFor(RacingExplorers.AlmostFinished, "explorer");
        var boats = LocationChallengeSeed.ApatinRaceChainHiddenBoats;

        var hunt = await client.GetFromJsonAsync<LocationChallengeHuntDto>(
            $"/api/games/location-challenges/solving/{boats.Id}?lobbyId={LobbySeed.ApatinLobbyInPlay.Id}", JsonOptions);

        hunt!.Id.Should().Be(boats.Id);
    }

    [Fact]
    public async Task Location_challenge_in_a_race_is_hidden_from_an_explorer_who_does_not_take_part()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync(
            $"/api/games/location-challenges/solving/{LocationChallengeSeed.ApatinRaceChainHiddenBoats.Id}?lobbyId={LobbySeed.ApatinLobbyInPlay.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Execution_of_a_social_challenge_in_a_race_is_shown_only_to_the_team_that_solves_it()
    {
        var foxClient = Factory.CreateClientFor(RacingExplorers.FirstFox, "explorer");
        var owlClient = Factory.CreateClientFor(RacingExplorers.FirstOwl, "explorer");
        var url = $"/api/games/social-challenges/{SocialChallengeSeed.PublishedKulaRaceChainGathering.Id}/execution?lobbyId={LobbySeed.KulaLobbyInPlay.Id}";

        var foxExecution = await foxClient.GetFromJsonAsync<SocialChallengeExecutionDto>(url, JsonOptions);
        var owlResponse = await owlClient.GetAsync(url);

        foxExecution.Should().NotBeNull();
        owlResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
