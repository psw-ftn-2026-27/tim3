using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.ExperienceCount;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.ExperienceCount;

public class ExperienceCountQueryTests : BaseIntegrationTest
{
    public ExperienceCountQueryTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Total_experience_is_the_sum_of_solved_quizzes_location_and_social_challenges_and_unfinished_ones_add_nothing()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var expected = QuizParticipationSeed.SolvedDanubeParkWithTwoCorrect.ExperienceGained!.Value
            + LocationChallengeParticipationSeed.ExplorerSolvedTheOldTown.ExperienceGained!.Value
            + SocialChallengeExecutionSeed.NoonOnTheSquareSolvedByExplorerAndSecondExplorer.Participants
                .Single(participant => participant.ExplorerId == WellKnownUsers.Explorer).ExperienceGained!.Value;

        var total = await client.GetFromJsonAsync<TotalExperienceDto>("/api/games/experience", JsonOptions);

        total!.TotalExperience.Should().Be(expected);
    }

    [Fact]
    public async Task Explorer_with_a_saved_total_experience_sees_that_value()
    {
        var explorerExperience = ExplorerExperienceSeed.SecondExplorerWithSavedTotal;
        var client = Factory.CreateClientFor(explorerExperience.ExplorerId, "explorer");

        var total = await client.GetFromJsonAsync<TotalExperienceDto>("/api/games/experience", JsonOptions);

        total!.TotalExperience.Should().Be(explorerExperience.TotalExperience);
    }

    [Fact]
    public async Task Total_experience_does_not_include_experience_of_other_explorers()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var expected = SocialChallengeExecutionSeed.NoonOnTheSquareSolvedBySecondAndThirdExplorer.Participants
            .Single(participant => participant.ExplorerId == WellKnownUsers.ThirdExplorer).ExperienceGained!.Value;

        var total = await client.GetFromJsonAsync<TotalExperienceDto>("/api/games/experience", JsonOptions);

        total!.TotalExperience.Should().Be(expected);
    }

    [Fact]
    public async Task Explorer_without_any_participation_has_zero_total_experience()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.FifthExplorer, "explorer");

        var total = await client.GetFromJsonAsync<TotalExperienceDto>("/api/games/experience", JsonOptions);

        total!.TotalExperience.Should().Be(0);
    }

    [Fact]
    public async Task Anonymous_user_cannot_view_total_experience()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync("/api/games/experience");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_view_total_experience()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync("/api/games/experience");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
