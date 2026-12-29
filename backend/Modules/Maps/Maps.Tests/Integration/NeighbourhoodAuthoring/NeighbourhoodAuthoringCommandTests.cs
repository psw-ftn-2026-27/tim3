using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Maps.Core.NeighbourhoodAuthoring;
using Maps.Infrastructure.Persistence;
using Maps.Tests.Integration.Seeds;
using Microsoft.EntityFrameworkCore;
using Shared.Tests;
using Xunit;

namespace Maps.Tests.Integration.NeighbourhoodAuthoring;

public class NeighbourhoodAuthoringCommandTests : BaseIntegrationTest
{
    private const string NeighbourhoodsUrl = "/api/maps/neighbourhoods";

    public NeighbourhoodAuthoringCommandTests(MapsApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Added_neighbourhood_is_stored_with_its_name_and_its_points_in_the_order_they_were_placed()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var request = new SaveNeighbourhoodDto("Harbour",
        [
            new(45.292345678901234, 19.861234567890123), new(45.281, 19.85), new(45.28, 19.88), new(45.295, 19.875)
        ]);

        var response = await client.PostAsJsonAsync(NeighbourhoodsUrl, request);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var id = await response.Content.ReadFromJsonAsync<Guid>(JsonOptions);
        using var context = Factory.CreateContext<MapsDbContext>();
        var stored = await context.Neighbourhoods.SingleAsync(neighbourhood => neighbourhood.Id == id);
        stored.Name.Should().Be(request.Name);
        stored.Boundary.Points.Select(point => new BoundaryPointDto(point.Latitude, point.Longitude))
            .Should().Equal(request.Points);
    }

    [Fact]
    public async Task Added_neighbourhood_that_overlaps_with_another_is_not_stored_and_the_reason_names_the_other()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var countBefore = await CountNeighbourhoodsAsync();

        var response = await client.PostAsJsonAsync(NeighbourhoodsUrl, OverlappingWithOldTown());

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).Should().Contain(NeighbourhoodSeed.OldTown.Name);
        (await CountNeighbourhoodsAsync()).Should().Be(countBefore);
    }

    [Fact]
    public async Task Changed_neighbourhood_keeps_its_identity_and_the_neighbour_stays_the_same()
    {
        var existing = NeighbourhoodSeed.RiversideSharingASideWithOldTown;
        var neighbour = NeighbourhoodSeed.OldTown;
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var request = new SaveNeighbourhoodDto("Quay", [new(45.25, 19.85), new(45.27, 19.85), new(45.265, 19.89)]);
        var countBefore = await CountNeighbourhoodsAsync();

        var response = await client.PutAsJsonAsync($"{NeighbourhoodsUrl}/{existing.Id}", request);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<MapsDbContext>();
        var changed = await context.Neighbourhoods.SingleAsync(neighbourhood => neighbourhood.Id == existing.Id);
        changed.Name.Should().Be(request.Name);
        changed.Boundary.Points.Select(point => new BoundaryPointDto(point.Latitude, point.Longitude))
            .Should().Equal(request.Points);
        var storedNeighbour = await context.Neighbourhoods.SingleAsync(neighbourhood => neighbourhood.Id == neighbour.Id);
        storedNeighbour.Name.Should().Be(neighbour.Name);
        storedNeighbour.Boundary.Should().Be(neighbour.Boundary);
        (await CountNeighbourhoodsAsync()).Should().Be(countBefore);
    }

    [Fact]
    public async Task Change_that_makes_a_neighbourhood_overlap_with_another_is_not_stored()
    {
        var existing = NeighbourhoodSeed.RiversideSharingASideWithOldTown;
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PutAsJsonAsync($"{NeighbourhoodsUrl}/{existing.Id}", OverlappingWithOldTown());

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var context = Factory.CreateContext<MapsDbContext>();
        var stored = await context.Neighbourhoods.SingleAsync(neighbourhood => neighbourhood.Id == existing.Id);
        stored.Name.Should().Be(existing.Name);
        stored.Boundary.Should().Be(existing.Boundary);
    }

    [Fact]
    public async Task Neighbourhood_that_does_not_exist_cannot_be_changed()
    {
        var id = Guid.NewGuid();
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var countBefore = await CountNeighbourhoodsAsync();

        var response = await client.PutAsJsonAsync($"{NeighbourhoodsUrl}/{id}", FarFromTheOthers());

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await CountNeighbourhoodsAsync()).Should().Be(countBefore);
    }

    [Fact]
    public async Task Deleted_neighbourhood_no_longer_exists()
    {
        var existing = NeighbourhoodSeed.OldTown;
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var countBefore = await CountNeighbourhoodsAsync();

        var response = await client.DeleteAsync($"{NeighbourhoodsUrl}/{existing.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<MapsDbContext>();
        (await context.Neighbourhoods.AnyAsync(neighbourhood => neighbourhood.Id == existing.Id)).Should().BeFalse();
        (await CountNeighbourhoodsAsync()).Should().Be(countBefore - 1);
    }

    [Fact]
    public async Task Neighbourhood_that_does_not_exist_cannot_be_deleted()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var countBefore = await CountNeighbourhoodsAsync();

        var response = await client.DeleteAsync($"{NeighbourhoodsUrl}/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await CountNeighbourhoodsAsync()).Should().Be(countBefore);
    }

    [Theory]
    [InlineData("POST", null, HttpStatusCode.Unauthorized)]
    [InlineData("PUT", null, HttpStatusCode.Unauthorized)]
    [InlineData("DELETE", null, HttpStatusCode.Unauthorized)]
    [InlineData("POST", "explorer", HttpStatusCode.Forbidden)]
    [InlineData("PUT", "explorer", HttpStatusCode.Forbidden)]
    [InlineData("DELETE", "explorer", HttpStatusCode.Forbidden)]
    public async Task Only_a_signed_in_administrator_can_add_change_and_delete_neighbourhoods(
        string method, string? role, HttpStatusCode expected)
    {
        var client = role is null ? Factory.CreateClient() : Factory.CreateClientFor(WellKnownUsers.Explorer, role);
        var url = method == "POST" ? NeighbourhoodsUrl : $"{NeighbourhoodsUrl}/{NeighbourhoodSeed.OldTown.Id}";
        using var request = new HttpRequestMessage(new HttpMethod(method), url)
        {
            Content = method == "DELETE" ? null : JsonContent.Create(FarFromTheOthers())
        };

        var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(expected);
    }

    private async Task<int> CountNeighbourhoodsAsync()
    {
        using var context = Factory.CreateContext<MapsDbContext>();
        return await context.Neighbourhoods.CountAsync();
    }

    private static SaveNeighbourhoodDto OverlappingWithOldTown()
    {
        return new SaveNeighbourhoodDto("Market", [new(45.26, 19.84), new(45.26, 19.82), new(45.28, 19.82)]);
    }

    private static SaveNeighbourhoodDto FarFromTheOthers()
    {
        return new SaveNeighbourhoodDto("Hills", [new(45.20, 19.80), new(45.20, 19.82), new(45.21, 19.81)]);
    }
}
