using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.ThematicChallengeAuthoring;
using Games.Tests.Integration.Seeds;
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
            new ChainChallengeDto(quiz.Id, ChainChallengeType.Quiz, quiz.Title, quiz.ExperiencePoints),
            new ChainChallengeDto(socialChallenge.Id, ChainChallengeType.SocialChallenge, socialChallenge.Name, socialChallenge.ExperienceGained),
            new ChainChallengeDto(locationChallenge.Id, ChainChallengeType.LocationChallenge, locationChallenge.Name, locationChallenge.ExperienceGained)
        });
    }
}
