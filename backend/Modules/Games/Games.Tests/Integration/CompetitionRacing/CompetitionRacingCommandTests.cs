using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.QuizPlaying;
using Games.Domain.LocationChallenges;
using Games.Domain.Races;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.CompetitionRacing;

public class CompetitionRacingCommandTests : BaseIntegrationTest
{
    public CompetitionRacingCommandTests(GamesApiFactory factory) : base(factory) { }

    private static RaceMember MemberOf(Race race, Guid explorerId) =>
        race.ParticipantOf(explorerId)!.Members.Single(member => member.ExplorerId == explorerId);

    [Fact]
    public async Task Last_solved_challenge_stores_the_finish_the_place_and_the_experience_and_increases_the_total()
    {
        var client = Factory.CreateClientFor(RacingExplorers.AlmostFinished, "explorer");
        var lobbyId = LobbySeed.ApatinLobbyInPlay.Id;
        var experience = CompetitionSeed.ActiveApatinRace.Details.ExperienceGained;

        var response = await client.PostAsync(
            $"/api/games/location-challenges/solving/{LocationChallengeSeed.ApatinRaceChainHiddenBoats.Id}/location-check?lobbyId={lobbyId}", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var race = assertContext.Races.Single(race => race.LobbyId == lobbyId);
        race.ParticipantOf(RacingExplorers.AlmostFinished)!.FinishedAt.Should().NotBeNull();
        race.ParticipantOf(RacingExplorers.AlmostFinished)!.Place.Should().Be(1);
        MemberOf(race, RacingExplorers.AlmostFinished).ExperienceGained.Should().Be(experience);
        assertContext.ExplorerExperiences.Single(stored => stored.ExplorerId == RacingExplorers.AlmostFinished)
            .TotalExperience.Should().Be(ExplorerExperienceSeed.AlmostFinishedWithSavedTotal.TotalExperience + experience);
        assertContext.Lobbies.Single(lobby => lobby.Id == lobbyId).GameEndsAt.Should().BeCloseTo(race.EndsAt, TimeSpan.FromMilliseconds(1));
    }

    [Fact]
    public async Task Quiz_solved_in_a_race_is_stored_as_solved_in_the_race()
    {
        var client = Factory.CreateClientFor(RacingExplorers.BeforeLastQuizAnswer, "explorer");
        var quiz = QuizSeed.PublishedApatinRaceChainQuiz;
        var lobbyId = LobbySeed.ApatinLobbyInPlay.Id;

        var response = await client.PostAsJsonAsync($"/api/games/quizzes/{quiz.Id}/answers?lobbyId={lobbyId}",
            new SubmitAnswerDto(quiz.Questions[2].Id, 0));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.Races.Single(race => race.LobbyId == lobbyId)
            .ParticipantOf(RacingExplorers.BeforeLastQuizAnswer)!.SolvedChallengeIds.Should().Equal(quiz.Id);
        assertContext.QuizParticipations.Single(participation => participation.ExplorerId == RacingExplorers.BeforeLastQuizAnswer
            && participation.LobbyId == lobbyId).SolvedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Quiz_started_in_a_race_is_stored_with_the_lobby_of_the_game()
    {
        var client = Factory.CreateClientFor(RacingExplorers.AtTheStart, "explorer");
        var lobbyId = LobbySeed.ApatinLobbyInPlay.Id;

        var response = await client.PostAsync($"/api/games/quizzes/{QuizSeed.PublishedApatinRaceChainQuiz.Id}/activate?lobbyId={lobbyId}", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.QuizParticipations.Single(participation => participation.ExplorerId == RacingExplorers.AtTheStart)
            .LobbyId.Should().Be(lobbyId);
    }

    [Fact]
    public async Task Solution_after_the_end_of_the_game_is_rejected_and_changes_neither_the_challenge_nor_the_race()
    {
        var client = Factory.CreateClientFor(RacingExplorers.YesterdaysLoser, "explorer");
        var lobbyId = LobbySeed.FinishedBecejLobby.Id;

        var response = await client.PostAsync(
            $"/api/games/location-challenges/solving/{LocationChallengeSeed.BecejRaceChainHiddenLocks.Id}/location-check?lobbyId={lobbyId}", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var participation = assertContext.LocationChallengeParticipations.Single(participation =>
            participation.ExplorerId == RacingExplorers.YesterdaysLoser && participation.LobbyId == lobbyId);
        participation.Status.Should().Be(LocationChallengeParticipationStatus.Active);
        participation.DiscoveredPointIds.Should().BeEmpty();
        assertContext.Races.Single(race => race.LobbyId == lobbyId)
            .ParticipantOf(RacingExplorers.YesterdaysLoser)!.SolvedChallengeIds.Should().BeEmpty();
    }

    [Fact]
    public async Task Challenge_solved_in_an_earlier_game_starts_anew_in_a_new_game_of_the_same_competition()
    {
        var client = Factory.CreateClientFor(RacingExplorers.YesterdaysWinner, "explorer");
        var lobbyId = LobbySeed.BecejLobbyInPlayWithoutStoredRace.Id;
        var challengeId = LocationChallengeSeed.BecejRaceChainHiddenLocks.Id;

        var response = await client.PostAsync($"/api/games/location-challenges/solving/{challengeId}/activation?lobbyId={lobbyId}", null);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var participations = assertContext.LocationChallengeParticipations
            .Where(participation => participation.ExplorerId == RacingExplorers.YesterdaysWinner).ToList();
        participations.Single(participation => participation.LobbyId == lobbyId).Status.Should().Be(LocationChallengeParticipationStatus.Active);
        participations.Single(participation => participation.LobbyId == LobbySeed.FinishedBecejLobby.Id)
            .Status.Should().Be(LocationChallengeParticipationStatus.Solved);
        assertContext.Races.Single(race => race.LobbyId == lobbyId)
            .ParticipantOf(RacingExplorers.YesterdaysWinner)!.SolvedChallengeIds.Should().BeEmpty();
    }

    [Fact]
    public async Task Solution_that_closes_the_race_rewards_the_whole_team_and_notifies_the_other_participants()
    {
        var client = Factory.CreateClientFor(RacingExplorers.SecondFox, "explorer");
        var lobbyId = LobbySeed.KulaLobbyInPlay.Id;
        var experience = CompetitionSeed.ActiveKulaTeamRace.Details.ExperienceGained;

        var response = await client.PostAsync(
            $"/api/games/social-challenges/{SocialChallengeSeed.PublishedKulaRaceChainGathering.Id}/position-reports?lobbyId={lobbyId}", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var race = assertContext.Races.Single(race => race.LobbyId == lobbyId);
        race.ClosedAt.Should().NotBeNull();
        MemberOf(race, RacingExplorers.FirstFox).ExperienceGained.Should().Be(experience);
        MemberOf(race, RacingExplorers.SecondFox).ExperienceGained.Should().Be(experience);
        assertContext.ExplorerExperiences.Single(stored => stored.ExplorerId == RacingExplorers.FirstFox)
            .TotalExperience.Should().Be(experience);
        var link = $"/games/lobbies/{lobbyId}/play";
        Factory.Notifications.Sent.Should().BeEquivalentTo([
            new SentNotification(RacingExplorers.FirstFox, "games.competition-finished", link),
            new SentNotification(RacingExplorers.FirstOwl, "games.competition-finished", link),
            new SentNotification(RacingExplorers.SecondOwl, "games.competition-finished", link)]);
    }

    [Fact]
    public async Task Solution_in_a_missing_lobby_changes_nothing()
    {
        var client = Factory.CreateClientFor(RacingExplorers.AlmostFinished, "explorer");

        var response = await client.PostAsync(
            $"/api/games/location-challenges/solving/{LocationChallengeSeed.ApatinRaceChainHiddenBoats.Id}/activation?lobbyId={Guid.NewGuid()}", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.LocationChallengeParticipations.Should().ContainSingle(participation =>
            participation.ExplorerId == RacingExplorers.AlmostFinished);
    }

    [Fact]
    public async Task First_action_in_a_game_can_be_abandoning_it_and_the_explorer_is_stored_as_abandoned_without_experience()
    {
        var client = Factory.CreateClientFor(RacingExplorers.YesterdaysLoser, "explorer");
        var lobbyId = LobbySeed.BecejLobbyInPlayWithoutStoredRace.Id;

        var response = await client.PostAsync($"/api/games/lobbies/{lobbyId}/race/abandon", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var race = assertContext.Races.Single(race => race.LobbyId == lobbyId);
        MemberOf(race, RacingExplorers.YesterdaysLoser).AbandonedAt.Should().NotBeNull();
        MemberOf(race, RacingExplorers.YesterdaysLoser).ExperienceGained.Should().BeNull();
        race.ClosedAt.Should().BeNull();
        Factory.Notifications.Sent.Should().BeEmpty();
    }

    [Fact]
    public async Task Abandoning_a_finished_game_is_rejected_and_changes_nothing()
    {
        var client = Factory.CreateClientFor(RacingExplorers.YesterdaysLoser, "explorer");
        var lobbyId = LobbySeed.FinishedBecejLobby.Id;

        var response = await client.PostAsync($"/api/games/lobbies/{lobbyId}/race/abandon", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        MemberOf(assertContext.Races.Single(race => race.LobbyId == lobbyId), RacingExplorers.YesterdaysLoser)
            .AbandonedAt.Should().BeNull();
    }

    [Fact]
    public async Task Abandoning_the_game_of_a_missing_lobby_stores_no_race()
    {
        var client = Factory.CreateClientFor(RacingExplorers.YesterdaysLoser, "explorer");
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var raceCountBefore = arrangeContext.Races.Count();

        var response = await client.PostAsync($"/api/games/lobbies/{Guid.NewGuid()}/race/abandon", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.Races.Count().Should().Be(raceCountBefore);
    }

    [Fact]
    public async Task Anonymous_user_cannot_abandon_a_game()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"/api/games/lobbies/{LobbySeed.ApatinLobbyInPlay.Id}/race/abandon", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_abandon_a_game()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync($"/api/games/lobbies/{LobbySeed.ApatinLobbyInPlay.Id}/race/abandon", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
