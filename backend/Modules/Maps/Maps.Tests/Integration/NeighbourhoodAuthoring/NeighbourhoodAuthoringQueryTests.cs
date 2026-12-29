using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Maps.Core.NeighbourhoodAuthoring;
using Maps.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Maps.Tests.Integration.NeighbourhoodAuthoring;

public class NeighbourhoodAuthoringQueryTests : BaseIntegrationTest
{
    public NeighbourhoodAuthoringQueryTests(MapsApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Explorer_gets_all_neighbourhoods_with_their_names_and_the_points_of_their_boundaries_in_order()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var expected = NeighbourhoodSeed.All.Select(neighbourhood => new NeighbourhoodDto(
            neighbourhood.Id,
            neighbourhood.Name,
            neighbourhood.Boundary.Points
                .Select(point => new BoundaryPointDto(point.Latitude, point.Longitude))
                .ToList()));

        var response = await client.GetAsync("/api/maps/neighbourhoods");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var neighbourhoods = await response.Content.ReadFromJsonAsync<List<NeighbourhoodDto>>(JsonOptions);
        neighbourhoods.Should().BeEquivalentTo(expected,
            options => options.WithStrictOrderingFor(neighbourhood => neighbourhood.Points));
    }

    [Fact]
    public async Task Anonymous_user_cannot_get_the_neighbourhoods()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync("/api/maps/neighbourhoods");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
