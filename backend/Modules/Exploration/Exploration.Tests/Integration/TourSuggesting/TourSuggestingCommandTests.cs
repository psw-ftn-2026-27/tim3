using System.Net;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.TourSuggesting;

public class TourSuggestingCommandTests : BaseIntegrationTest
{
    private static readonly string DismissUrl =
        $"/api/exploration/tour-suggestions/{TourSeed.PublishedVineyards.Id}/dismiss";

    public TourSuggestingCommandTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Tourist_dismisses_a_suggested_tour_and_the_dismissal_reaches_recommendations()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsync(DismissUrl, null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        Factory.Recommendations.Dismissals.Should().Contain((WellKnownUsers.Explorer, TourSeed.PublishedVineyards.Id));
    }

    [Fact]
    public async Task Anonymous_user_cannot_dismiss_a_suggested_tour()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsync(DismissUrl, null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_dismiss_a_suggested_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsync(DismissUrl, null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
