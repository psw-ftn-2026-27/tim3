using System.Net;
using FluentAssertions;
using Games.Domain.SocialChallengeExecutions;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.ThematicChallengeSolving;

public class ThematicChallengeSolvingCommandTests : BaseIntegrationTest
{
    public ThematicChallengeSolvingCommandTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Deactivation_stores_the_deactivated_execution_and_a_participation_without_an_active_challenge()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SeventhExplorer, "explorer");
        var participation = ThematicChallengeParticipationSeed.SeventhExplorerWithTheActiveHungaryGathering;
        var execution = SocialChallengeExecutionSeed.HungaryChainGatheringStartedBySeventhExplorer;

        var response = await client.PostAsync(
            $"/api/games/thematic-challenges/solving/{participation.ThematicChallengeId}/deactivation", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.SocialChallengeExecutions.Single(row => row.Id == execution.Id)
            .Status.Should().Be(SocialChallengeExecutionStatus.Deactivated);
        assertContext.ThematicChallengeParticipations.Single(row => row.Id == participation.Id)
            .ActiveChallengeId.Should().BeNull();
    }

    [Fact]
    public async Task Anonymous_user_cannot_deactivate_a_challenge_in_a_thematic_challenge()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync(
            $"/api/games/thematic-challenges/solving/{ThematicChallengeSeed.PublishedCurrentHungaryMonth.Id}/deactivation", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_deactivate_a_challenge_in_a_thematic_challenge()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync(
            $"/api/games/thematic-challenges/solving/{ThematicChallengeSeed.PublishedCurrentHungaryMonth.Id}/deactivation", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Explorer_who_has_not_started_the_thematic_challenge_cannot_deactivate_and_nothing_changes()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.FifthExplorer, "explorer");
        var hungary = ThematicChallengeSeed.PublishedCurrentHungaryMonth;
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var thematicParticipationCountBefore = arrangeContext.ThematicChallengeParticipations.Count();

        var response = await client.PostAsync($"/api/games/thematic-challenges/solving/{hungary.Id}/deactivation", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.ThematicChallengeParticipations.Count().Should().Be(thematicParticipationCountBefore);
    }
}
