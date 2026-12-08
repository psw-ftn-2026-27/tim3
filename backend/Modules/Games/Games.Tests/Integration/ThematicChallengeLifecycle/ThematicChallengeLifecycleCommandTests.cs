using System.Net;
using FluentAssertions;
using Games.Domain.Quizzes;
using Games.Domain.SocialChallenges;
using Games.Domain.ThematicChallenges;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.ThematicChallengeLifecycle;

public class ThematicChallengeLifecycleCommandTests : BaseIntegrationTest
{
    public ThematicChallengeLifecycleCommandTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Administrator_publishes_a_thematic_challenge_that_is_stored_as_published_with_its_chain()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var thematicChallengeId = ThematicChallengeSeed.DraftNoviSadWeekWithChain.Id;

        var response = await client.PostAsync($"/api/games/thematic-challenges/{thematicChallengeId}/publish", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.ThematicChallenges.Single(thematicChallenge => thematicChallenge.Id == thematicChallengeId);
        stored.Status.Should().Be(ThematicChallengeStatus.Published);
        stored.PublishedAt.Should().NotBeNull();
        assertContext.Quizzes.Single(quiz => quiz.Id == QuizSeed.DraftNoviSadWeekChainQuiz.Id)
            .Status.Should().Be(QuizStatus.Published);
        assertContext.SocialChallenges.Single(socialChallenge => socialChallenge.Id == SocialChallengeSeed.DraftNoviSadWeekChainGatheringOnTheQuay.Id)
            .Status.Should().Be(SocialChallengeStatus.Published);
    }

    [Fact]
    public async Task Thematic_challenge_rejected_because_of_a_chained_challenge_stores_neither_itself_nor_its_chain_as_published()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var thematicChallengeId = ThematicChallengeSeed.DraftSuboticaWeekWithUnpublishableChain.Id;

        var response = await client.PostAsync($"/api/games/thematic-challenges/{thematicChallengeId}/publish", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.ThematicChallenges.Single(thematicChallenge => thematicChallenge.Id == thematicChallengeId);
        stored.Status.Should().Be(ThematicChallengeStatus.Draft);
        stored.PublishedAt.Should().BeNull();
        assertContext.Quizzes.Single(quiz => quiz.Id == QuizSeed.DraftSuboticaWeekChainQuiz.Id)
            .Status.Should().Be(QuizStatus.Draft);
        assertContext.SocialChallenges.Single(socialChallenge => socialChallenge.Id == SocialChallengeSeed.DraftSuboticaWeekChainGatheringWithoutLocation.Id)
            .Status.Should().Be(SocialChallengeStatus.Draft);
    }

    [Fact]
    public async Task Monthly_thematic_challenge_is_not_published_while_another_monthly_is_current()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var thematicChallengeId = ThematicChallengeSeed.DraftCroatiaMonthWithChain.Id;

        var response = await client.PostAsync($"/api/games/thematic-challenges/{thematicChallengeId}/publish", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.ThematicChallenges.Single(thematicChallenge => thematicChallenge.Id == thematicChallengeId);
        stored.Status.Should().Be(ThematicChallengeStatus.Draft);
        stored.PublishedAt.Should().BeNull();
    }

    [Fact]
    public async Task Publication_of_a_missing_thematic_challenge_is_rejected()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var missingThematicChallengeId = Guid.NewGuid();
        int publishedCount;
        using (var arrangeContext = Factory.CreateContext<GamesDbContext>())
        {
            publishedCount = arrangeContext.ThematicChallenges.Count(thematicChallenge => thematicChallenge.Status == ThematicChallengeStatus.Published);
        }

        var response = await client.PostAsync($"/api/games/thematic-challenges/{missingThematicChallengeId}/publish", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.ThematicChallenges.Count(thematicChallenge => thematicChallenge.Status == ThematicChallengeStatus.Published)
            .Should().Be(publishedCount);
    }

    [Fact]
    public async Task Anonymous_user_cannot_publish_a_thematic_challenge()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync($"/api/games/thematic-challenges/{ThematicChallengeSeed.DraftNoviSadWeekWithChain.Id}/publish", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Explorer_cannot_publish_a_thematic_challenge()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsync($"/api/games/thematic-challenges/{ThematicChallengeSeed.DraftNoviSadWeekWithChain.Id}/publish", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
