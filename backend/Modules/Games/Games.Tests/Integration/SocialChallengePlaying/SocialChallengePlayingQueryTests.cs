using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.SocialChallengePlaying;
using Games.Domain.Chains;
using Games.Domain.SocialChallengeExecutions;
using Games.Domain.SocialChallenges;
using Games.Tests.Integration.Seeds;
using Shared.Domain;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.SocialChallengePlaying;

public class SocialChallengePlayingQueryTests : BaseIntegrationTest
{
    public SocialChallengePlayingQueryTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Explorer_lists_only_published_social_challenges_with_how_many_times_that_explorer_solved_each()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var now = DateTime.UtcNow;
        var publishedIds = SocialChallengeSeed.All
            .Where(socialChallenge => socialChallenge.Status == SocialChallengeStatus.Published
                && (socialChallenge.ChainMembership is null
                    || socialChallenge.ChainMembership.Kind == ChainKind.ThematicChallenge
                        && SocialChallengeExecutionSeed.All.Any(execution => execution.ChallengeId == socialChallenge.Id
                        && execution.Status == SocialChallengeExecutionStatus.Active && !execution.IsExpired(now))))
            .Select(socialChallenge => socialChallenge.Id);
        var noonOnTheSquare = SocialChallengeSeed.PublishedNoonOnTheSquare;
        var explorerSolvedCount = SocialChallengeExecutionSeed.All.Count(execution =>
            execution.ChallengeId == noonOnTheSquare.Id
            && execution.Status == SocialChallengeExecutionStatus.Solved
            && execution.Participants.Any(participant => participant.ExplorerId == WellKnownUsers.Explorer));

        var socialChallenges = await client.GetFromJsonAsync<PageResult<PublishedSocialChallengeDto>>(
            "/api/games/social-challenges/published", JsonOptions);

        socialChallenges!.Items.Select(socialChallenge => socialChallenge.Id).Should().BeEquivalentTo(publishedIds);
        socialChallenges.Items.Single(socialChallenge => socialChallenge.Id == noonOnTheSquare.Id)
            .SolvedCount.Should().Be(explorerSolvedCount);
    }

    [Fact]
    public async Task Social_challenge_from_a_chain_whose_execution_has_expired_is_not_listed_to_the_explorer()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var expiredExecution = SocialChallengeExecutionSeed.HungaryChainGatheringStartedBySeventhExplorer;

        var socialChallenges = await client.GetFromJsonAsync<PageResult<PublishedSocialChallengeDto>>(
            "/api/games/social-challenges/published", JsonOptions);

        socialChallenges!.Items.Should().NotContain(socialChallenge => socialChallenge.Id == expiredExecution.ChallengeId);
    }

    [Fact]
    public async Task Social_challenge_from_a_thematic_chain_is_not_listed_to_the_explorer()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var socialChallenges = await client.GetFromJsonAsync<PageResult<PublishedSocialChallengeDto>>(
            "/api/games/social-challenges/published", JsonOptions);

        socialChallenges!.Items.Should().NotContain(socialChallenge =>
            socialChallenge.Id == SocialChallengeSeed.DraftNoviSadWeekChainGatheringOnTheQuay.Id);
    }
}
