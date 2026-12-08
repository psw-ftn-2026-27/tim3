using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.ThematicChallengeAuthoring;
using Games.Domain.ThematicChallenges;
using Games.Tests.Integration.Seeds;
using Shared.Domain;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.ThematicChallengeAuthoring;

public class ThematicChallengeAuthoringQueryTests : BaseIntegrationTest
{
    public ThematicChallengeAuthoringQueryTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Thematic_challenge_page_shows_a_chain_with_challenges_of_all_three_types()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var seeded = ThematicChallengeSeed.DraftNoviSadWeekWithChain;
        var quiz = QuizSeed.DraftNoviSadWeekChainQuiz;
        var socialChallenge = SocialChallengeSeed.DraftNoviSadWeekChainGatheringOnTheQuay;
        var locationChallenge = LocationChallengeSeed.NoviSadWeekChainHiddenSquares;

        var thematicChallenge = await client.GetFromJsonAsync<ThematicChallengeDto>($"/api/games/thematic-challenges/{seeded.Id}", JsonOptions);

        thematicChallenge!.Id.Should().Be(seeded.Id);
        thematicChallenge.Chain.Should().BeEquivalentTo(new[]
        {
            new ChainChallengeDto(quiz.Id, ChainChallengeType.Quiz, quiz.Details.Title, quiz.Details.ExperiencePoints),
            new ChainChallengeDto(socialChallenge.Id, ChainChallengeType.SocialChallenge, socialChallenge.Name, socialChallenge.Completion.ExperienceGained),
            new ChainChallengeDto(locationChallenge.Id, ChainChallengeType.LocationChallenge, locationChallenge.Name, locationChallenge.ExperienceGained)
        });
    }

    [Theory]
    [InlineData(ThematicChallengeKind.Weekly)]
    [InlineData(ThematicChallengeKind.Monthly)]
    public async Task Thematic_challenge_list_filtered_by_kind_shows_only_challenges_of_that_kind(ThematicChallengeKind kind)
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var thematicChallenges = await client.GetFromJsonAsync<PageResult<ThematicChallengeSummaryDto>>(
            $"/api/games/thematic-challenges?kind={kind}", JsonOptions);

        var expectedIds = ThematicChallengeSeed.All
            .Where(thematicChallenge => thematicChallenge.Kind == kind)
            .Select(thematicChallenge => thematicChallenge.Id)
            .ToList();
        thematicChallenges!.TotalCount.Should().Be(expectedIds.Count);
        thematicChallenges.Items.Select(thematicChallenge => thematicChallenge.Id).Should().BeEquivalentTo(expectedIds);
    }

    [Fact]
    public async Task Current_thematic_challenges_are_only_published_and_unexpired_ones_one_of_each_kind()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var currentMonthly = ThematicChallengeSeed.PublishedCurrentHungaryMonth;

        var current = await client.GetFromJsonAsync<CurrentThematicChallengesDto>("/api/games/thematic-challenges/current", JsonOptions);

        current!.Monthly.Should().Be(new CurrentThematicChallengeDto(currentMonthly.Id, currentMonthly.Name, currentMonthly.Image));
        current.Weekly.Should().BeNull();
    }

    [Fact]
    public async Task Missing_thematic_challenge_is_not_found()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync($"/api/games/thematic-challenges/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
