using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Maps.Core;
using Maps.Core.WalkingRoutes;
using Maps.Infrastructure;
using Maps.Infrastructure.Persistence;
using Maps.Tests.Integration.Seeds;
using Microsoft.Extensions.DependencyInjection;
using Shared.Infrastructure.Caching;
using Shared.Infrastructure.ExternalServices;
using Shared.Tests;
using Xunit;

namespace Maps.Tests.Integration.WalkingRoutes;

public class WalkingRoutesQueryTests : BaseIntegrationTest
{
    public WalkingRoutesQueryTests(MapsApiFactory factory) : base(factory) { }

    private static readonly LocationDto Start = new(45.2671, 19.8335);
    private static readonly LocationDto Finish = new(45.2551, 19.8451);

    private static string AddressFor(params LocationDto[] locations)
    {
        var query = locations.Select((location, index) => string.Create(CultureInfo.InvariantCulture,
            $"locations[{index}].latitude={location.Latitude}&locations[{index}].longitude={location.Longitude}"));
        return $"/api/maps/walking-routes?{string.Join("&", query)}";
    }

    private FakeRoutingService Routing() =>
        (FakeRoutingService)Factory.Services.GetRequiredService<IRoutingService>();

    private NamedCache FreshCache() =>
        Factory.Services.GetServices<NamedCache>().Single(cache => cache.Name == WalkingRouteCache.Name);

    [Fact]
    public async Task Walking_route_through_the_given_locations_has_the_points_and_length_in_kilometres_the_routing_service_found()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync(AddressFor(Start, Finish));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<WalkingRouteDto>(JsonOptions);
        body!.Points.Should().Equal(FakeRoutingService.Route.Points);
        body.LengthInKilometres.Should().Be(FakeRoutingService.Route.LengthInKilometres);
        body.IsStale.Should().BeFalse();
    }

    [Fact]
    public async Task Walking_route_with_a_part_the_routing_service_cannot_find_ends_in_an_error_instead_of_an_empty_or_partial_route()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync(AddressFor(Start, FakeRoutingService.Unreachable, Finish));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Walking_route_is_refused_as_unavailable_instead_of_failing_as_a_server_error_when_the_routing_service_is_down()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync(AddressFor(Start, FakeRoutingService.OutOfService, Finish));

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
    }

    [Fact]
    public async Task Walking_route_through_a_location_outside_the_allowed_range_is_rejected_without_asking_the_routing_service()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var callsBefore = Routing().Calls;

        var response = await client.GetAsync(AddressFor(Start, new LocationDto(91, 19.8451)));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        Routing().Calls.Should().Be(callsBefore);
    }

    [Fact]
    public async Task Walking_route_asked_for_again_arrives_without_asking_the_routing_service_again()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        await client.GetAsync(AddressFor(Start, Finish));
        var callsBefore = Routing().Calls;

        var response = await client.GetAsync(AddressFor(Start, Finish));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<WalkingRouteDto>(JsonOptions);
        body!.Points.Should().Equal(FakeRoutingService.Route.Points);
        body.LengthInKilometres.Should().Be(FakeRoutingService.Route.LengthInKilometres);
        Routing().Calls.Should().Be(callsBefore);
    }

    [Fact]
    public async Task Walking_route_the_routing_service_did_not_find_is_not_kept_so_the_next_request_asks_again()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        await client.GetAsync(AddressFor(Start, FakeRoutingService.Unreachable, Finish));
        var callsBefore = Routing().Calls;

        var response = await client.GetAsync(AddressFor(Start, FakeRoutingService.Unreachable, Finish));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        Routing().Calls.Should().Be(callsBefore + 1);
    }

    [Fact]
    public async Task Walking_route_asked_for_after_restoring_the_seeded_baseline_asks_the_routing_service_again()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        await client.GetAsync(AddressFor(Start, Finish));
        Factory.Reseed<MapsDbContext>(MapsSeed.All);
        var callsBefore = Routing().Calls;

        var response = await client.GetAsync(AddressFor(Start, Finish));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        Routing().Calls.Should().Be(callsBefore + 1);
    }

    [Theory]
    [InlineData(ExternalServiceUnavailableReason.Unavailable)]
    [InlineData(ExternalServiceUnavailableReason.QuotaExhausted)]
    public async Task Walking_route_found_earlier_arrives_marked_as_stale_when_the_routing_service_cannot_answer(
        ExternalServiceUnavailableReason reason)
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        await client.GetAsync(AddressFor(Start, Finish));
        FreshCache().Clear();
        Routing().DownBecause = reason;

        var response = await client.GetAsync(AddressFor(Start, Finish));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<WalkingRouteDto>(JsonOptions);
        body!.Points.Should().Equal(FakeRoutingService.Route.Points);
        body.LengthInKilometres.Should().Be(FakeRoutingService.Route.LengthInKilometres);
        body.IsStale.Should().BeTrue();
    }

    [Fact]
    public async Task Walking_route_found_earlier_is_refused_as_unavailable_when_the_routing_service_has_no_key()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        await client.GetAsync(AddressFor(Start, Finish));
        FreshCache().Clear();
        Routing().DownBecause = ExternalServiceUnavailableReason.NotConfigured;

        var response = await client.GetAsync(AddressFor(Start, Finish));

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
    }

    [Fact]
    public async Task Walking_route_the_routing_service_did_not_find_is_refused_as_unavailable_instead_of_stale_when_it_is_down()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        await client.GetAsync(AddressFor(Start, FakeRoutingService.Unreachable, Finish));
        Routing().DownBecause = ExternalServiceUnavailableReason.Unavailable;

        var response = await client.GetAsync(AddressFor(Start, FakeRoutingService.Unreachable, Finish));

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
    }

    [Fact]
    public async Task Anonymous_user_cannot_get_a_walking_route()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync(AddressFor(Start, Finish));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
