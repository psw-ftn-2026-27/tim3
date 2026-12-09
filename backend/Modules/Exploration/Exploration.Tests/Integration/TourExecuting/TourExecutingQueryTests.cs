using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Exploration.Application.TourExecuting;
using Exploration.Application.Tours;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.TourExecuting;

public class TourExecutingQueryTests : BaseIntegrationTest
{
    private const string ActiveTourUrl = "/api/exploration/tour-executions/active";

    public TourExecutingQueryTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Active_tour_shows_its_first_key_point_as_the_next_one_without_its_secret()
    {
        var tour = TourSeed.PublishedOldTownWithHiddenMiddleKeyPoint;
        var firstKeyPoint = tour.KeyPoints.Single(keyPoint => keyPoint.Order == 1);
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var body = await client.GetStringAsync(ActiveTourUrl);

        var activeTour = JsonSerializer.Deserialize<ActiveTourDto>(body, JsonOptions);
        activeTour.Should().BeEquivalentTo(new ActiveTourDto(tour.Id, tour.Name, new NextKeyPointDto(
            firstKeyPoint.Name, new GeoLocationDto(firstKeyPoint.Location.Latitude, firstKeyPoint.Location.Longitude))));
        Regex.Unescape(body).Should().NotContain(firstKeyPoint.Secret);
    }

    [Fact]
    public async Task Tourist_without_an_active_tour_sees_none()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync(ActiveTourUrl);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Anonymous_user_cannot_see_an_active_tour()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync(ActiveTourUrl);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_see_an_active_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync(ActiveTourUrl);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
