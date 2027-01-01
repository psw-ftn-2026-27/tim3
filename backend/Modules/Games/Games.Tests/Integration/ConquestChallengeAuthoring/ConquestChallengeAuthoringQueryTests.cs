using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.ConquestChallengeAuthoring;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.ConquestChallengeAuthoring;

public class ConquestChallengeAuthoringQueryTests : BaseIntegrationTest
{
    public ConquestChallengeAuthoringQueryTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Administrator_sees_whether_a_quiz_is_for_conquest_and_the_neighbourhood_of_its_location()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var quizId = QuizSeed.PublishedConquestGalleryQuizInOldTown.Id;

        var conquest = await client.GetFromJsonAsync<QuizConquestDto>($"/api/games/conquest/quizzes/{quizId}", JsonOptions);

        conquest.Should().Be(new QuizConquestDto(true, true, NeighbourhoodSeed.OldTown.Name));
    }

    [Fact]
    public async Task Administrator_sees_whether_a_location_challenge_is_for_conquest_and_the_neighbourhood_of_its_start()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var challengeId = LocationChallengeSeed.CornersOfTheOldTown.Id;

        var conquest = await client.GetFromJsonAsync<LocationChallengeConquestDto>($"/api/games/conquest/location-challenges/{challengeId}", JsonOptions);

        conquest.Should().Be(new LocationChallengeConquestDto(false, NeighbourhoodSeed.OldTown.Name));
    }

    [Fact]
    public async Task Overview_shows_only_conquest_challenges_by_neighbourhood_and_those_outside_all_separately()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var quizInside = QuizSeed.PublishedConquestGalleryQuizInOldTown;
        var quizOutside = QuizSeed.DraftConquestLighthouseQuizOutsideNeighbourhoods;
        var challengeInside = LocationChallengeSeed.ConquestCourtyardsInOldTown;
        var challengeOutside = LocationChallengeSeed.ConquestMonasteriesOutsideNeighbourhoods;

        var overview = await client.GetFromJsonAsync<ConquestOverviewDto>("/api/games/conquest", JsonOptions);

        overview!.Neighbourhoods.Select(neighbourhood => neighbourhood.Name)
            .Should().BeEquivalentTo(NeighbourhoodSeed.All.Select(neighbourhood => neighbourhood.Name));
        var oldTown = overview.Neighbourhoods.Single(neighbourhood => neighbourhood.Id == NeighbourhoodSeed.OldTown.Id);
        oldTown.Quizzes.Should().Contain(new ConquestQuizDto(quizInside.Id, quizInside.Details.Title, quizInside.Status));
        oldTown.LocationChallenges.Should().Contain(new ConquestLocationChallengeDto(challengeInside.Id, challengeInside.Name));
        overview.QuizzesOutsideNeighbourhoods.Should().Contain(new ConquestQuizDto(quizOutside.Id, quizOutside.Details.Title, quizOutside.Status));
        overview.LocationChallengesOutsideNeighbourhoods.Should().Contain(new ConquestLocationChallengeDto(challengeOutside.Id, challengeOutside.Name));
        overview.Neighbourhoods.SelectMany(neighbourhood => neighbourhood.Quizzes)
            .Concat(overview.QuizzesOutsideNeighbourhoods)
            .Select(quiz => quiz.Id)
            .Should().BeEquivalentTo(QuizSeed.All.Where(quiz => quiz.IsForConquest).Select(quiz => quiz.Id));
        overview.Neighbourhoods.SelectMany(neighbourhood => neighbourhood.LocationChallenges)
            .Concat(overview.LocationChallengesOutsideNeighbourhoods)
            .Select(challenge => challenge.Id)
            .Should().BeEquivalentTo(LocationChallengeSeed.All.Where(challenge => challenge.IsForConquest).Select(challenge => challenge.Id));
    }

    [Theory]
    [InlineData("quizzes")]
    [InlineData("location-challenges")]
    public async Task Conquest_of_a_missing_challenge_cannot_be_seen(string challenges)
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync($"/api/games/conquest/{challenges}/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
