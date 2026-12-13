using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.PersonalGoals;
using Games.Domain.ExplorerExperiences;
using Games.Domain.PersonalGoals;
using Games.Infrastructure.Persistence;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.PersonalGoals;

public class PersonalGoalsCommandTests : BaseIntegrationTest
{
    public PersonalGoalsCommandTests(GamesApiFactory factory) : base(factory) { }

    private static CreateGoalDto ValidGoal() =>
        new(PersonalGoalType.SolveChallenges, ExperienceSource.Quiz, 3, DateTime.UtcNow.Date.AddDays(7));

    [Fact]
    public async Task Explorer_sets_a_valid_goal_and_it_is_saved()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var request = ValidGoal();
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var goalCountBefore = arrangeContext.PersonalGoals.Count();

        var response = await client.PostAsJsonAsync("/api/games/personal-goals", request, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var createdId = await response.Content.ReadFromJsonAsync<Guid>(JsonOptions);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.PersonalGoals.Count().Should().Be(goalCountBefore + 1);
        var stored = assertContext.PersonalGoals.Single(goal => goal.Id == createdId);
        stored.ExplorerId.Should().Be(WellKnownUsers.Explorer);
        stored.Type.Should().Be(PersonalGoalType.SolveChallenges);
        stored.ChallengeType.Should().Be(ExperienceSource.Quiz);
        stored.TargetValue.Should().Be(3);
        stored.Deadline.Should().Be(request.Deadline);
    }

    [Fact]
    public async Task Explorer_with_five_active_goals_cannot_set_a_sixth_and_nothing_is_saved()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.NinthExplorer, "explorer");
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var goalCountBefore = arrangeContext.PersonalGoals.Count();

        var response = await client.PostAsJsonAsync("/api/games/personal-goals", ValidGoal(), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.PersonalGoals.Count().Should().Be(goalCountBefore);
    }

    [Fact]
    public async Task Anonymous_user_cannot_set_a_goal()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/games/personal-goals", ValidGoal(), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_set_a_goal()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsJsonAsync("/api/games/personal-goals", ValidGoal(), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
