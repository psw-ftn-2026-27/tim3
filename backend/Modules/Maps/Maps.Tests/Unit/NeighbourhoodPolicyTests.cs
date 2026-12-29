using FluentAssertions;
using Maps.Core.Neighbourhoods;
using Maps.Core.UserPositions;
using Shared.Domain.Exceptions;
using Xunit;

namespace Maps.Tests.Unit;

public class NeighbourhoodPolicyTests
{
    [Theory]
    [InlineData("Čika Bošina ulica")]
    [InlineData("ČIKA BOŠINA ULICA")]
    [InlineData("  čika bošina ulica ")]
    public void Name_that_differs_only_in_case_and_outer_spaces_is_already_taken(string name)
    {
        var existing = new Neighbourhood("Čika Bošina ulica", TriangleFrom(19.80));
        var added = new Neighbourhood(name, TriangleFrom(19.90));

        var check = () => NeighbourhoodPolicy.EnsureFitsAmong(added, [existing]);

        check.Should().Throw<DomainException>();
    }

    [Fact]
    public void Neighbourhood_that_overlaps_with_any_other_is_rejected()
    {
        var distant = new Neighbourhood("Petrovaradin", TriangleFrom(19.90));
        var overlapped = new Neighbourhood("Liman", TriangleFrom(19.80));
        var added = new Neighbourhood("Grbavica", TriangleFrom(19.81));

        var check = () => NeighbourhoodPolicy.EnsureFitsAmong(added, [distant, overlapped]);

        check.Should().Throw<DomainException>();
    }

    [Fact]
    public void Neighbourhood_with_its_own_name_beside_the_others_is_accepted()
    {
        var existing = new Neighbourhood("Liman", TriangleFrom(19.80));
        var added = new Neighbourhood("Grbavica", TriangleFrom(19.82));

        var check = () => NeighbourhoodPolicy.EnsureFitsAmong(added, [existing]);

        check.Should().NotThrow();
    }

    [Fact]
    public void Changed_neighbourhood_is_not_compared_with_itself()
    {
        var neighbourhood = new Neighbourhood("Liman", TriangleFrom(19.80));
        neighbourhood.Change("Liman", TriangleFrom(19.81));

        var check = () => NeighbourhoodPolicy.EnsureFitsAmong(neighbourhood, [neighbourhood]);

        check.Should().NotThrow();
    }

    [Fact]
    public void Place_on_a_common_border_belongs_to_the_same_neighbourhood_whatever_their_order()
    {
        var west = new Neighbourhood("Liman", TriangleFrom(19.80));
        var east = new Neighbourhood("Grbavica", TriangleFrom(19.82));
        var commonPoint = new Coordinates(45.23, 19.82);

        var found = (NeighbourhoodPolicy.FindAt(commonPoint, [west, east]), NeighbourhoodPolicy.FindAt(commonPoint, [east, west]));

        var expected = west.Id < east.Id ? west : east;
        found.Should().Be((expected, expected));
    }

    private static Boundary TriangleFrom(double longitude)
    {
        return new Boundary(
        [
            new Coordinates(45.23, longitude), new Coordinates(45.23, longitude + 0.02),
            new Coordinates(45.24, longitude + 0.01)
        ]);
    }
}
