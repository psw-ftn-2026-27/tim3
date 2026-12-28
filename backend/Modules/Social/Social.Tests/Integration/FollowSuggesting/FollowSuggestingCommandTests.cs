using System.Net;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Social.Tests.Integration.FollowSuggesting;

public class FollowSuggestingCommandTests : BaseIntegrationTest
{
    public FollowSuggestingCommandTests(SocialApiFactory factory) : base(factory) { }

    [Fact]
    public async Task User_dismisses_a_suggested_person_and_the_dismissal_reaches_recommendations()
    {
        var dismissedUserId = Guid.NewGuid();
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsync($"/api/social/follow-suggestions/{dismissedUserId}/dismiss", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        Factory.Recommendations.Dismissals.Should().Contain((WellKnownUsers.Explorer, dismissedUserId));
    }

    [Fact]
    public async Task Anonymous_user_cannot_dismiss_a_suggestion()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync(
            $"/api/social/follow-suggestions/{WellKnownUsers.FifthExplorer}/dismiss", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_dismiss_a_suggestion()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync(
            $"/api/social/follow-suggestions/{WellKnownUsers.FifthExplorer}/dismiss", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
