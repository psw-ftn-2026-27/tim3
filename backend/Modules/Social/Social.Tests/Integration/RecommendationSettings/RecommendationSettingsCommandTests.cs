using System.Net;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Social.Tests.Integration.RecommendationSettings;

public class RecommendationSettingsCommandTests : BaseIntegrationTest
{
    public RecommendationSettingsCommandTests(SocialApiFactory factory) : base(factory) { }

    [Fact]
    public async Task User_opts_out_and_the_choice_reaches_recommendations()
    {
        var userId = Guid.NewGuid();
        var client = Factory.CreateClientFor(userId, "explorer");

        var response = await client.PostAsync("/api/social/recommendation-settings/opt-out", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        Factory.Recommendations.OptOuts.Should().Contain(userId);
    }

    [Fact]
    public async Task User_opts_in_again_and_the_choice_reaches_recommendations()
    {
        var userId = Guid.NewGuid();
        var client = Factory.CreateClientFor(userId, "explorer");

        var response = await client.PostAsync("/api/social/recommendation-settings/opt-in", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        Factory.Recommendations.OptIns.Should().Contain(userId);
    }

    [Fact]
    public async Task Anonymous_user_cannot_opt_out()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync("/api/social/recommendation-settings/opt-out", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_opt_out()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync("/api/social/recommendation-settings/opt-out", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Anonymous_user_cannot_opt_in()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync("/api/social/recommendation-settings/opt-in", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_opt_in()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync("/api/social/recommendation-settings/opt-in", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
