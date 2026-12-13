using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.PersonalGoals;
using Games.Domain.ExplorerExperiences;
using Games.Domain.PersonalGoals;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.PersonalGoals;

public class PersonalGoalsCommandTests : BaseIntegrationTest
{
    public PersonalGoalsCommandTests(GamesApiFactory factory) : base(factory) { }

    private static CreateGoalDto ValidGoal() =>
        new(PersonalGoalType.SolveChallenges, ExperienceSource.Quiz, 3, DateTime.UtcNow.Date.AddDays(7));

    private static EditGoalDto ValidEdit() =>
        new(50000, new DateTime(2098, 6, 1, 0, 0, 0, DateTimeKind.Utc));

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

    [Fact]
    public async Task Explorer_edits_the_target_value_and_deadline_of_an_active_goal_and_they_are_saved()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var goalId = PersonalGoalSeed.ExplorerCollectingExperience.Id;
        var request = ValidEdit();

        var response = await client.PutAsJsonAsync($"/api/games/personal-goals/{goalId}", request, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.PersonalGoals.Single(goal => goal.Id == goalId);
        stored.TargetValue.Should().Be(request.TargetValue);
        stored.Deadline.Should().Be(request.Deadline);
    }

    [Fact]
    public async Task Explorer_cannot_edit_a_goal_of_another_explorer_and_it_stays_unchanged()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.NinthExplorer, "explorer");
        var seeded = PersonalGoalSeed.ExplorerCollectingExperience;

        var response = await client.PutAsJsonAsync($"/api/games/personal-goals/{seeded.Id}", ValidEdit(), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.PersonalGoals.Single(goal => goal.Id == seeded.Id);
        stored.TargetValue.Should().Be(seeded.TargetValue);
        stored.Deadline.Should().Be(seeded.Deadline);
    }

    [Fact]
    public async Task Explorer_cannot_edit_an_expired_goal_and_it_stays_unchanged()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var seeded = PersonalGoalSeed.ExplorerExpiredCollectingExperience;

        var response = await client.PutAsJsonAsync($"/api/games/personal-goals/{seeded.Id}", ValidEdit(), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.PersonalGoals.Single(goal => goal.Id == seeded.Id);
        stored.TargetValue.Should().Be(seeded.TargetValue);
        stored.Deadline.Should().Be(seeded.Deadline);
    }

    [Fact]
    public async Task Anonymous_user_cannot_edit_a_goal()
    {
        var client = Factory.CreateClient();

        var response = await client.PutAsJsonAsync(
            $"/api/games/personal-goals/{PersonalGoalSeed.ExplorerCollectingExperience.Id}", ValidEdit(), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_edit_a_goal()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PutAsJsonAsync(
            $"/api/games/personal-goals/{PersonalGoalSeed.ExplorerCollectingExperience.Id}", ValidEdit(), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Explorer_deletes_an_active_goal_and_it_no_longer_exists()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var goalId = PersonalGoalSeed.ExplorerCollectingExperience.Id;

        var response = await client.DeleteAsync($"/api/games/personal-goals/{goalId}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.PersonalGoals.Any(goal => goal.Id == goalId).Should().BeFalse();
    }

    [Fact]
    public async Task Explorer_cannot_delete_a_goal_of_another_explorer_and_it_stays_saved()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.NinthExplorer, "explorer");
        var goalId = PersonalGoalSeed.ExplorerCollectingExperience.Id;

        var response = await client.DeleteAsync($"/api/games/personal-goals/{goalId}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.PersonalGoals.Any(goal => goal.Id == goalId).Should().BeTrue();
    }

    [Fact]
    public async Task Explorer_cannot_delete_a_fulfilled_goal_and_it_stays_saved()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var goalId = PersonalGoalSeed.ExplorerFulfilledSolvingASocialChallenge.Id;

        var response = await client.DeleteAsync($"/api/games/personal-goals/{goalId}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.PersonalGoals.Any(goal => goal.Id == goalId).Should().BeTrue();
    }

    [Fact]
    public async Task Anonymous_user_cannot_delete_a_goal()
    {
        var client = Factory.CreateClient();

        var response = await client.DeleteAsync($"/api/games/personal-goals/{PersonalGoalSeed.ExplorerCollectingExperience.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_delete_a_goal()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.DeleteAsync($"/api/games/personal-goals/{PersonalGoalSeed.ExplorerCollectingExperience.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
