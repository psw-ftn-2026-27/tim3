using FluentAssertions;
using Maps.Core.Neighbourhoods;
using Maps.Core.UserPositions;
using Shared.Domain.Exceptions;
using Xunit;

namespace Maps.Tests.Unit;

public class NeighbourhoodTests
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Neighbourhood_cannot_be_created_without_a_name(string name)
    {
        var creation = () => new Neighbourhood(name, Triangle());

        creation.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Neighbourhood_cannot_lose_its_name_in_a_change(string name)
    {
        var neighbourhood = new Neighbourhood("Liman", Triangle());

        var change = () => neighbourhood.Change(name, Triangle());

        change.Should().Throw<DomainException>();
        neighbourhood.Name.Should().Be("Liman");
    }

    [Fact]
    public void Change_cannot_add_or_remove_points_of_the_boundary()
    {
        var neighbourhood = new Neighbourhood("Liman", Triangle());
        var withFourPoints = new Boundary(
        [
            new Coordinates(45.23, 19.83), new Coordinates(45.23, 19.85),
            new Coordinates(45.24, 19.85), new Coordinates(45.24, 19.83)
        ]);

        var change = () => neighbourhood.Change("Liman 2", withFourPoints);

        change.Should().Throw<DomainException>();
        neighbourhood.Name.Should().Be("Liman");
        neighbourhood.Boundary.Should().Be(Triangle());
    }

    private static Boundary Triangle()
    {
        return new Boundary(
            [new Coordinates(45.23, 19.83), new Coordinates(45.23, 19.85), new Coordinates(45.24, 19.84)]);
    }
}
