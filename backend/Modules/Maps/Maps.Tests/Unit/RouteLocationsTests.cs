using FluentAssertions;
using Maps.Core;
using Maps.Core.WalkingRoutes;
using Shared.Domain.Exceptions;
using Xunit;

namespace Maps.Tests.Unit;

public class RouteLocationsTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Route_cannot_have_fewer_than_two_locations(int count)
    {
        var locations = Locations(count);

        var creation = () => new RouteLocations(locations);

        creation.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(90.0001, 19.8451)]
    [InlineData(-90.0001, 19.8451)]
    [InlineData(45.2551, 180.0001)]
    [InlineData(45.2551, -180.0001)]
    [InlineData(double.NaN, 19.8451)]
    public void Route_cannot_have_a_location_outside_the_allowed_latitude_or_longitude_range(double latitude, double longitude)
    {
        var locations = Locations(2);
        locations.Add(new LocationDto(latitude, longitude));

        var creation = () => new RouteLocations(locations);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Route_with_two_locations_is_accepted()
    {
        var locations = Locations(2);

        var creation = () => new RouteLocations(locations);

        creation.Should().NotThrow();
    }

    [Fact]
    public void Same_locations_in_the_same_order_are_the_same_route()
    {
        var route = new RouteLocations(Locations(3));

        var same = new RouteLocations(Locations(3));

        same.Should().Be(route);
    }

    [Fact]
    public void Same_locations_in_reverse_order_are_a_different_route()
    {
        var route = new RouteLocations(Locations(3));

        var reversed = new RouteLocations(Enumerable.Reverse(Locations(3)).ToList());

        reversed.Should().NotBe(route);
    }

    [Fact]
    public void Changing_the_list_after_creating_the_route_does_not_change_the_route()
    {
        var locations = Locations(2);
        var route = new RouteLocations(locations);

        locations.Add(new LocationDto(45.26, 19.90));

        route.Should().Be(new RouteLocations(Locations(2)));
    }

    private static List<LocationDto> Locations(int count)
    {
        return Enumerable.Range(0, count)
            .Select(index => new LocationDto(45.25, 19.84 + index * 0.01))
            .ToList();
    }
}
