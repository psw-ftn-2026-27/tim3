using FluentAssertions;
using Maps.Contracts;
using Maps.Core;
using Maps.Core.UserPositions;
using Maps.Infrastructure;
using Maps.Infrastructure.Persistence;
using Maps.Tests.Integration.Seeds;
using Microsoft.Extensions.DependencyInjection;
using Shared.Domain.Exceptions;
using Shared.Infrastructure.Caching;
using Shared.Infrastructure.ExternalServices;
using Shared.Tests;
using Xunit;

namespace Maps.Tests.Integration;

// Other modules reach Maps only through IMapsApi, so the contract is tested the way they call it:
// resolved from the host's container, one call per test.
public class MapsApiTests : BaseIntegrationTest
{
    public MapsApiTests(MapsApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Another_module_gets_the_coordinates_and_the_time_of_a_users_stored_position()
    {
        var existing = UserPositionSeed.ExplorerAtFreedomSquare;
        using var scope = Factory.Services.CreateScope();
        var mapsApi = scope.ServiceProvider.GetRequiredService<IMapsApi>();

        var position = await mapsApi.GetCurrentPositionAsync(existing.UserId);

        position.Should().Be(new CurrentPosition(
            existing.Coordinates.Latitude, existing.Coordinates.Longitude, existing.SetAt));
    }

    [Fact]
    public async Task Another_module_gets_no_position_for_a_user_who_has_not_set_one_instead_of_a_default_location()
    {
        using var scope = Factory.Services.CreateScope();
        var mapsApi = scope.ServiceProvider.GetRequiredService<IMapsApi>();

        var position = await mapsApi.GetCurrentPositionAsync(WellKnownUsers.SecondExplorer);

        position.Should().BeNull();
    }

    [Fact]
    public async Task Another_module_gets_the_city_and_the_country_at_the_given_coordinates()
    {
        using var scope = Factory.Services.CreateScope();
        var mapsApi = scope.ServiceProvider.GetRequiredService<IMapsApi>();

        var place = await mapsApi.FindPlaceAsync(45.2551, 19.8451);

        place.Should().Be(PlaceLookup.Found(FakeReverseGeocodingService.NoviSad));
    }

    [Fact]
    public async Task Place_is_looked_up_at_coordinates_rounded_to_two_decimals()
    {
        using var scope = Factory.Services.CreateScope();
        var mapsApi = scope.ServiceProvider.GetRequiredService<IMapsApi>();

        await mapsApi.FindPlaceAsync(45.2551, 19.8451);

        Geocoding().LastAsked.Should().Be(new Coordinates(45.26, 19.85));
    }

    [Fact]
    public async Task Place_asked_for_near_an_earlier_one_arrives_without_asking_the_geocoding_service_again()
    {
        using var scope = Factory.Services.CreateScope();
        var mapsApi = scope.ServiceProvider.GetRequiredService<IMapsApi>();
        await mapsApi.FindPlaceAsync(45.2551, 19.8451);
        var callsBefore = Geocoding().Calls;

        var place = await mapsApi.FindPlaceAsync(45.2560, 19.8460);

        place.Should().Be(PlaceLookup.Found(FakeReverseGeocodingService.NoviSad));
        Geocoding().Calls.Should().Be(callsBefore);
    }

    [Fact]
    public async Task Coordinates_without_a_place_give_no_place_and_are_not_kept_so_the_next_call_asks_again()
    {
        using var scope = Factory.Services.CreateScope();
        var mapsApi = scope.ServiceProvider.GetRequiredService<IMapsApi>();
        var sea = FakeReverseGeocodingService.OpenSea;
        await mapsApi.FindPlaceAsync(sea.Latitude, sea.Longitude);
        var callsBefore = Geocoding().Calls;

        var place = await mapsApi.FindPlaceAsync(sea.Latitude, sea.Longitude);

        place.Should().Be(PlaceLookup.NoPlace());
        Geocoding().Calls.Should().Be(callsBefore + 1);
    }

    [Fact]
    public async Task Another_module_hears_that_the_place_is_unavailable_instead_of_getting_an_error_when_the_geocoding_service_is_down()
    {
        using var scope = Factory.Services.CreateScope();
        var mapsApi = scope.ServiceProvider.GetRequiredService<IMapsApi>();
        var down = FakeReverseGeocodingService.OutOfService;

        var place = await mapsApi.FindPlaceAsync(down.Latitude, down.Longitude);

        place.Should().Be(PlaceLookup.Unavailable());
    }

    [Theory]
    [InlineData(ExternalServiceUnavailableReason.Unavailable)]
    [InlineData(ExternalServiceUnavailableReason.QuotaExhausted)]
    public async Task Another_module_gets_the_place_found_earlier_when_the_geocoding_service_cannot_answer(
        ExternalServiceUnavailableReason reason)
    {
        using var scope = Factory.Services.CreateScope();
        var mapsApi = scope.ServiceProvider.GetRequiredService<IMapsApi>();
        await mapsApi.FindPlaceAsync(45.2551, 19.8451);
        FreshCache().Clear();
        Geocoding().DownBecause = reason;

        var place = await mapsApi.FindPlaceAsync(45.2551, 19.8451);

        place.Should().Be(PlaceLookup.Found(FakeReverseGeocodingService.NoviSad));
    }

    [Fact]
    public async Task Another_module_hears_that_the_place_is_unavailable_when_the_geocoding_service_has_no_key_even_if_found_earlier()
    {
        using var scope = Factory.Services.CreateScope();
        var mapsApi = scope.ServiceProvider.GetRequiredService<IMapsApi>();
        await mapsApi.FindPlaceAsync(45.2551, 19.8451);
        FreshCache().Clear();
        Geocoding().DownBecause = ExternalServiceUnavailableReason.NotConfigured;

        var place = await mapsApi.FindPlaceAsync(45.2551, 19.8451);

        place.Should().Be(PlaceLookup.Unavailable());
    }

    [Fact]
    public async Task Coordinates_without_a_place_give_unavailable_instead_of_an_earlier_answer_when_the_geocoding_service_is_down()
    {
        using var scope = Factory.Services.CreateScope();
        var mapsApi = scope.ServiceProvider.GetRequiredService<IMapsApi>();
        var sea = FakeReverseGeocodingService.OpenSea;
        await mapsApi.FindPlaceAsync(sea.Latitude, sea.Longitude);
        Geocoding().DownBecause = ExternalServiceUnavailableReason.Unavailable;

        var place = await mapsApi.FindPlaceAsync(sea.Latitude, sea.Longitude);

        place.Should().Be(PlaceLookup.Unavailable());
    }

    [Fact]
    public async Task Place_asked_for_after_restoring_the_seeded_baseline_asks_the_geocoding_service_again()
    {
        using var scope = Factory.Services.CreateScope();
        var mapsApi = scope.ServiceProvider.GetRequiredService<IMapsApi>();
        await mapsApi.FindPlaceAsync(45.2551, 19.8451);
        Factory.Reseed<MapsDbContext>(MapsSeed.All);
        var callsBefore = Geocoding().Calls;

        await mapsApi.FindPlaceAsync(45.2551, 19.8451);

        Geocoding().Calls.Should().Be(callsBefore + 1);
    }

    [Theory]
    [InlineData(90.1, 19.8)]
    [InlineData(90.004, 19.8)]
    [InlineData(45.2, -180.1)]
    public async Task Place_is_not_looked_up_at_coordinates_outside_the_allowed_range(double latitude, double longitude)
    {
        using var scope = Factory.Services.CreateScope();
        var mapsApi = scope.ServiceProvider.GetRequiredService<IMapsApi>();

        var finding = () => mapsApi.FindPlaceAsync(latitude, longitude);

        await finding.Should().ThrowAsync<DomainException>();
    }

    [Fact]
    public async Task Another_module_gets_all_neighbourhoods_with_the_points_of_their_boundaries_in_order()
    {
        using var scope = Factory.Services.CreateScope();
        var mapsApi = scope.ServiceProvider.GetRequiredService<IMapsApi>();
        var expected = NeighbourhoodSeed.All.Select(neighbourhood => new NeighbourhoodArea(
            neighbourhood.Id,
            neighbourhood.Name,
            neighbourhood.Boundary.Points.Select(point => new MapLocation(point.Latitude, point.Longitude)).ToList()));

        var neighbourhoods = await mapsApi.GetNeighbourhoodsAsync();

        neighbourhoods.Should().BeEquivalentTo(expected,
            options => options.WithStrictOrderingFor(neighbourhood => neighbourhood.Boundary));
    }

    [Fact]
    public async Task Another_module_gets_the_neighbourhood_of_each_location_in_the_order_asked_and_none_outside_all()
    {
        using var scope = Factory.Services.CreateScope();
        var mapsApi = scope.ServiceProvider.GetRequiredService<IMapsApi>();
        List<MapLocation> locations = [new(45.26, 19.86), new(45.40, 19.84), new(45.26, 19.84), new(45.26, 19.86)];

        var ids = await mapsApi.FindNeighbourhoodIdsAsync(locations);

        var riverside = NeighbourhoodSeed.RiversideSharingASideWithOldTown.Id;
        ids.Should().Equal(riverside, null, NeighbourhoodSeed.OldTown.Id, riverside);
    }

    [Fact]
    public async Task Neighbourhoods_are_not_looked_up_when_one_of_the_locations_is_outside_the_allowed_range()
    {
        using var scope = Factory.Services.CreateScope();
        var mapsApi = scope.ServiceProvider.GetRequiredService<IMapsApi>();

        var finding = () => mapsApi.FindNeighbourhoodIdsAsync([new(45.26, 19.84), new(90.1, 19.84)]);

        await finding.Should().ThrowAsync<DomainException>();
    }

    private FakeReverseGeocodingService Geocoding() =>
        (FakeReverseGeocodingService)Factory.Services.GetRequiredService<IReverseGeocodingService>();

    private NamedCache FreshCache() =>
        Factory.Services.GetServices<NamedCache>().Single(cache => cache.Name == PlaceCache.Name);
}
