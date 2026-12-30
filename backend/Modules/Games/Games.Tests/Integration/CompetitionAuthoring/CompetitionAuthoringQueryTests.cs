using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.CompetitionAuthoring;
using Games.Application.Competitions;
using Games.Application.ThematicChallenges;
using Games.Tests.Integration.Seeds;
using Shared.Domain;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.CompetitionAuthoring;

public class CompetitionAuthoringQueryTests : BaseIntegrationTest
{
    public CompetitionAuthoringQueryTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Administrator_sees_all_competitions()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var competitions = await client.GetFromJsonAsync<PageResult<CompetitionSummaryDto>>("/api/games/competitions", JsonOptions);

        competitions!.TotalCount.Should().Be(CompetitionSeed.All.Length);
        competitions.Items.Should().BeEquivalentTo(CompetitionSeed.All.Select(competition => new CompetitionSummaryDto(
            competition.Id, competition.Details.Name, competition.Type, competition.Details.ExperienceGained, competition.Status)));
    }

    [Fact]
    public async Task Individual_competition_page_shows_its_data_and_its_chain()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var seeded = CompetitionSeed.DraftIndividualRaceWithChain;
        var quiz = QuizSeed.DraftIndividualRaceChainQuiz;
        var locationChallenge = LocationChallengeSeed.IndividualRaceChainHiddenFountains;

        var competition = await client.GetFromJsonAsync<CompetitionDto>($"/api/games/competitions/{seeded.Id}", JsonOptions);

        competition.Should().BeEquivalentTo(new CompetitionDto(seeded.Id, seeded.Details.Name, seeded.Details.Description, seeded.Type,
            seeded.Status, seeded.Details.ExperienceGained, seeded.GatheringLocation.Latitude, seeded.GatheringLocation.Longitude,
            seeded.Limits.MaxParticipants, seeded.Limits.MaxTeamSize, 90,
            [new CompetitionChallengeDto(quiz.Id, ChainChallengeType.Quiz, quiz.Details.Title, null, null),
             new CompetitionChallengeDto(locationChallenge.Id, ChainChallengeType.LocationChallenge, locationChallenge.Name,
                 locationChallenge.StartLocation.Latitude, locationChallenge.StartLocation.Longitude)]));
    }

    [Fact]
    public async Task Team_competition_page_shows_the_social_challenges_in_its_chain()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var socialChallenge = SocialChallengeSeed.DraftTeamRaceChainGatheringOfFour;

        var competition = await client.GetFromJsonAsync<CompetitionDto>(
            $"/api/games/competitions/{CompetitionSeed.DraftTeamRaceWithChain.Id}", JsonOptions);

        competition!.Chain.Should().Equal(
            new CompetitionChallengeDto(socialChallenge.Id, ChainChallengeType.SocialChallenge, socialChallenge.Name,
                socialChallenge.Location!.Latitude, socialChallenge.Location.Longitude));
    }

    [Fact]
    public async Task Missing_competition_is_not_found()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync($"/api/games/competitions/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Anonymous_user_cannot_list_competitions()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync("/api/games/competitions");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Explorer_cannot_list_competitions()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync("/api/games/competitions");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Anonymous_user_cannot_view_a_competition()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync($"/api/games/competitions/{CompetitionSeed.DraftTeamRaceWithChain.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Explorer_cannot_view_a_competition()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync($"/api/games/competitions/{CompetitionSeed.DraftTeamRaceWithChain.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
