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
    public async Task Total_experience_is_the_sum_of_experience_from_quizzes_location_and_social_challenges()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var total = await client.GetFromJsonAsync<TotalExperienceDto>("/api/games/experience", JsonOptions);

        total!.TotalExperience.Should().Be(SeededExperienceOf(WellKnownUsers.Explorer));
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

        var total = await client.GetFromJsonAsync<TotalExperienceDto>("/api/games/experience", JsonOptions);

        total!.TotalExperience.Should().Be(SeededExperienceOf(WellKnownUsers.ThirdExplorer));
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

    private static int SeededExperienceOf(Guid explorerId)
    {
        var quizExperience = QuizParticipationSeed.All
            .Where(participation => participation.ExplorerId == explorerId)
            .Sum(participation => participation.ExperienceGained ?? 0);
        var locationChallengeExperience = LocationChallengeParticipationSeed.All
            .Where(participation => participation.ExplorerId == explorerId)
            .Sum(participation => participation.ExperienceGained ?? 0);
        var socialChallengeExperience = SocialChallengeExecutionSeed.All
            .SelectMany(execution => execution.Participants)
            .Where(participant => participant.ExplorerId == explorerId)
            .Sum(participant => participant.ExperienceGained ?? 0);

        return quizExperience + locationChallengeExperience + socialChallengeExperience;
    }
}
