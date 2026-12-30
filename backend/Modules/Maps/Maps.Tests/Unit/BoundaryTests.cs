using FluentAssertions;
using Maps.Core.Neighbourhoods;
using Maps.Core.UserPositions;
using Shared.Domain.Exceptions;
using Xunit;

namespace Maps.Tests.Unit;

public class BoundaryTests
{
    // A square around the centre of Novi Sad. Each case below is a second boundary, written as
    // latitude and longitude of its points in order.
    private static readonly double[] Square = [45.25, 19.83, 45.25, 19.85, 45.27, 19.85, 45.27, 19.83];

    [Theory]
    [InlineData(2)]
    [InlineData(31)]
    public void Boundary_cannot_have_fewer_than_three_or_more_than_thirty_points(int count)
    {
        var points = PointsOnCircle(count);

        var creation = () => new Boundary(points);

        creation.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(3)]
    [InlineData(30)]
    public void Boundary_with_three_to_thirty_points_is_accepted(int count)
    {
        var points = PointsOnCircle(count);

        var creation = () => new Boundary(points);

        creation.Should().NotThrow();
    }

    [Theory]
    [InlineData(new[] { 45.25, 19.83, 45.27, 19.85, 45.25, 19.85, 45.27, 19.83 })] // two edges cross
    [InlineData(new[] { 45.25, 19.83, 45.25, 19.85, 45.27, 19.85, 45.24, 19.84 })] // the closing edge is reached by a crossing one
    [InlineData(new[] { 45.25, 19.83, 45.25, 19.85, 45.27, 19.85, 45.25, 19.84 })] // a point lies on another edge
    [InlineData(new[] { 45.25, 19.83, 45.25, 19.85, 45.25, 19.84 })] // all points on one line
    [InlineData(new[] { 45.25, 19.83, 45.25, 19.85, 45.25, 19.85, 45.27, 19.84 })] // the same point twice in a row
    public void Boundary_whose_edges_cross_or_touch_each_other_is_rejected(double[] points)
    {
        var creation = () => BoundaryOf(points);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Boundary_that_bends_inwards_or_has_a_point_in_the_middle_of_a_straight_side_is_accepted()
    {
        var creation = () => BoundaryOf(45.25, 19.83, 45.25, 19.84, 45.25, 19.85, 45.27, 19.85, 45.26, 19.84, 45.27, 19.83);

        creation.Should().NotThrow();
    }

    [Theory]
    [InlineData(new[] { 45.26, 19.84, 45.26, 19.86, 45.28, 19.86, 45.28, 19.84 })] // a corner inside
    [InlineData(new[] { 45.255, 19.82, 45.255, 19.86, 45.265, 19.86, 45.265, 19.82 })] // crosses it, no point of either inside
    [InlineData(new[] { 45.255, 19.835, 45.255, 19.845, 45.265, 19.845, 45.265, 19.835 })] // contained
    [InlineData(new[] { 45.25, 19.83, 45.25, 19.84, 45.27, 19.84, 45.27, 19.83 })] // contained, sharing sides
    [InlineData(new[] { 45.25, 19.84, 45.26, 19.85, 45.27, 19.84, 45.26, 19.83 })] // contained, every point on a side
    [InlineData(new[] { 45.25, 19.83, 45.25, 19.85, 45.27, 19.83 })] // half of it, every point at a corner
    [InlineData(new[] { 45.25, 19.83, 45.25, 19.85, 45.27, 19.85, 45.27, 19.83 })] // identical
    [InlineData(new[] { 45.27, 19.85, 45.25, 19.85, 45.25, 19.84, 45.25, 19.83, 45.27, 19.83 })] // same area, other points
    public void Boundaries_with_a_common_area_overlap(double[] points)
    {
        var square = BoundaryOf(Square);
        var other = BoundaryOf(points);

        var overlaps = (square.OverlapsWith(other), other.OverlapsWith(square));

        overlaps.Should().Be((true, true));
    }

    [Theory]
    [InlineData(new[] { 45.27, 19.85, 45.27, 19.87, 45.29, 19.87, 45.29, 19.85 })] // one common point
    [InlineData(new[] { 45.26, 19.85, 45.25, 19.87, 45.27, 19.87 })] // its point on a side
    [InlineData(new[] { 45.25, 19.85, 45.25, 19.87, 45.27, 19.87, 45.27, 19.85 })] // a whole side
    [InlineData(new[] { 45.255, 19.85, 45.255, 19.87, 45.265, 19.87, 45.265, 19.85 })] // a part of a side
    [InlineData(new[] { 45.26, 19.85, 45.26, 19.87, 45.29, 19.87, 45.29, 19.85 })] // a part of a side, beyond the corner
    [InlineData(new[] { 45.25, 19.90, 45.25, 19.92, 45.27, 19.92, 45.27, 19.90 })] // apart
    public void Boundaries_that_share_only_points_or_sides_or_nothing_do_not_overlap(double[] points)
    {
        var square = BoundaryOf(Square);
        var neighbour = BoundaryOf(points);

        var overlaps = (square.OverlapsWith(neighbour), neighbour.OverlapsWith(square));

        overlaps.Should().Be((false, false));
    }

    [Fact]
    public void Neighbour_filling_a_bay_between_common_points_does_not_overlap()
    {
        var withBay = BoundaryOf(45.25, 19.83, 45.25, 19.85, 45.27, 19.85, 45.26, 19.84, 45.27, 19.83);
        var filling = BoundaryOf(45.27, 19.85, 45.26, 19.84, 45.27, 19.83);

        var overlaps = withBay.OverlapsWith(filling);

        overlaps.Should().BeFalse();
    }

    [Theory]
    [InlineData(1.0 / 3)]
    [InlineData(1.0 / 7)]
    [InlineData(0.9)]
    public void Point_on_a_slanted_side_is_not_an_overlap_although_doubles_cannot_place_it_exactly(double place)
    {
        var south = new Coordinates(45.25134287654321, 19.84217365478912);
        var north = new Coordinates(45.26789123456789, 19.85912345678901);
        var onSide = new Coordinates(
            south.Latitude + (north.Latitude - south.Latitude) * place,
            south.Longitude + (north.Longitude - south.Longitude) * place);
        var west = new Boundary([south, north, new Coordinates(45.26, 19.82)]);
        var east = new Boundary([south, onSide, new Coordinates(45.255, 19.88)]);

        var overlaps = (west.OverlapsWith(east), east.OverlapsWith(west));

        overlaps.Should().Be((false, false));
    }

    [Theory]
    [InlineData(45.26, 19.84, true)] // inside
    [InlineData(45.26, 19.85, true)] // on a side
    [InlineData(45.27, 19.85, true)] // at a corner
    [InlineData(45.26, 19.86, false)] // beside it
    [InlineData(45.27, 19.82, false)] // outside, level with a side
    public void Boundary_contains_the_places_inside_and_on_its_border(double latitude, double longitude, bool expected)
    {
        var square = BoundaryOf(Square);

        var contains = square.Contains(new Coordinates(latitude, longitude));

        contains.Should().Be(expected);
    }

    private static Boundary BoundaryOf(params double[] latitudesAndLongitudes)
    {
        return new Boundary(latitudesAndLongitudes.Chunk(2).Select(point => new Coordinates(point[0], point[1])));
    }

    private static List<Coordinates> PointsOnCircle(int count)
    {
        return Enumerable.Range(0, count)
            .Select(index => 2 * Math.PI * index / count)
            .Select(angle => new Coordinates(45.26 + 0.01 * Math.Sin(angle), 19.84 + 0.01 * Math.Cos(angle)))
            .ToList();
    }
}
