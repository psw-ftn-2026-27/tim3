using System.Net.Http.Json;
using System.Net;
using FluentAssertions;
using Games.Application.Quizzes;
using Games.Application.ThematicChallengeSolving;
using Games.Application.ThematicChallenges;
using Games.Domain.ThematicChallengeParticipations;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.ThematicChallengeSolving;

public class ThematicChallengeSolvingQueryTests : BaseIntegrationTest
{
    public ThematicChallengeSolvingQueryTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Thematic_challenge_shows_the_states_of_its_chain_and_the_experience_earned_with_the_bonus()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.EighthExplorer, "explorer");
        var hungary = ThematicChallengeSeed.PublishedCurrentHungaryMonth;
        var participation = ThematicChallengeParticipationSeed.EighthExplorerSolvedHungaryMonth;
        var gathering = SocialChallengeSeed.PublishedHungaryMonthChainGatheringOnTheChainBridge;
        var budapestBridges = LocationChallengeSeed.HungaryMonthChainBudapestBridges;
        var lakeBalaton = LocationChallengeSeed.HungaryMonthChainLakeBalaton;
        var gatheringExperience = SocialChallengeExecutionSeed.HungaryChainGatheringSolvedByEighthAndNinthExplorer.Participants
            .Single(participant => participant.ExplorerId == WellKnownUsers.EighthExplorer).ExperienceGained!.Value;
        var budapestExperience = LocationChallengeParticipationSeed.EighthExplorerSolvedBudapestBridges.ExperienceGained!.Value;
        var balatonExperience = LocationChallengeParticipationSeed.EighthExplorerSolvedLakeBalaton.ExperienceGained!.Value;
        var danubeQuiz = QuizSeed.PublishedHungaryMonthChainDanubeQuiz;
        var danubeQuizExperience = QuizParticipationSeed.EighthExplorerSolvedTheDanubeQuiz.ExperienceGained!.Value;

        var thematicChallenge = await client.GetFromJsonAsync<ThematicChallengePlayDto>(
            $"/api/games/thematic-challenges/solving/{hungary.Id}", JsonOptions);

        thematicChallenge!.Id.Should().Be(hungary.Id);
        thematicChallenge.IsSolved.Should().BeTrue();
        thematicChallenge.Chain.Should().BeEquivalentTo(new[]
        {
            new ChainChallengeToSolveDto(danubeQuiz.Id, ChainChallengeType.Quiz, danubeQuiz.Details.Title, danubeQuizExperience, ChainChallengeState.Solved,
                danubeQuiz.Details.Description, new LocationDto(danubeQuiz.Location!.Latitude, danubeQuiz.Location.Longitude)),
            new ChainChallengeToSolveDto(gathering.Id, ChainChallengeType.SocialChallenge, gathering.Name, gatheringExperience, ChainChallengeState.Solved,
                null, new LocationDto(gathering.Location!.Latitude, gathering.Location.Longitude)),
            new ChainChallengeToSolveDto(budapestBridges.Id, ChainChallengeType.LocationChallenge, budapestBridges.Name, budapestExperience, ChainChallengeState.Solved,
                null, new LocationDto(budapestBridges.StartLocation.Latitude, budapestBridges.StartLocation.Longitude)),
            new ChainChallengeToSolveDto(lakeBalaton.Id, ChainChallengeType.LocationChallenge, lakeBalaton.Name, balatonExperience, ChainChallengeState.Solved,
                null, new LocationDto(lakeBalaton.StartLocation.Latitude, lakeBalaton.StartLocation.Longitude))
        });
        thematicChallenge.ExperienceEarned.Should().Be(danubeQuizExperience + gatheringExperience + budapestExperience + balatonExperience
            + participation.ExperienceGained!.Value);
    }

    [Fact]
    public async Task Expired_thematic_challenge_is_not_found()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync(
            $"/api/games/thematic-challenges/solving/{ThematicChallengeSeed.PublishedExpiredBelgradeWeek.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
