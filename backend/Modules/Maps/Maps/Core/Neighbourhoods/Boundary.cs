using Maps.Core.UserPositions;
using Shared.Domain.Exceptions;

namespace Maps.Core.Neighbourhoods;

// The boundary closes from the last point to the first. Longitude and latitude are used as plain
// x and y, which is accurate enough for areas the size of a city.
public sealed record Boundary
{
    public const int MinPoints = 3;
    public const int MaxPoints = 30;

    // Points closer than this, in degrees (about 0.1 mm), are treated as the same place, because a
    // point that should lie on an edge rarely lies on it exactly when coordinates are doubles.
    private const double Tolerance = 1e-9;

    private readonly List<Coordinates> _points = [];

    public IReadOnlyList<Coordinates> Points => _points.AsReadOnly();

    private Boundary() { }

    public Boundary(IEnumerable<Coordinates> points)
    {
        _points = points.ToList();
        if (_points.Count < MinPoints || _points.Count > MaxPoints)
        {
            throw new DomainException($"A boundary must have between {MinPoints} and {MaxPoints} points.");
        }
        if (HasCrossingEdges())
        {
            throw new DomainException("The edges of a boundary must not cross or touch each other.");
        }
    }

    // Two boundaries share an area when a part of one's border runs inside the other, or when they
    // have the same border. Checking the points alone is not enough: two boundaries can overlap
    // although every point of each lies on the border of the other.
    public bool OverlapsWith(Boundary other)
    {
        var middlesOfParts = MiddlesOfPartsSplitBy(other);

        return middlesOfParts.Any(other.HasInside)
            || other.MiddlesOfPartsSplitBy(this).Any(HasInside)
            || middlesOfParts.All(other.HasOnBorder);
    }

    // The border belongs to the boundary, so a point on it is contained too.
    public bool Contains(Coordinates point)
    {
        return HasOnBorder(point) || HasInside(point);
    }

    // A record compares a list by reference. Two boundaries are equal when they have the same
    // points in the same order.
    public bool Equals(Boundary? other)
    {
        return other is not null && _points.SequenceEqual(other._points);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var point in _points)
        {
            hash.Add(point);
        }

        return hash.ToHashCode();
    }

    private bool HasCrossingEdges()
    {
        var edges = Edges();
        for (var i = 0; i < edges.Count; i++)
        {
            // The next edge starts where this one ends, so it may only not turn back over it.
            var next = edges[(i + 1) % edges.Count];
            if (Distance(next.End, edges[i]) <= Tolerance || Distance(edges[i].Start, next) <= Tolerance)
            {
                return true;
            }
            for (var j = i + 2; j < edges.Count; j++)
            {
                var closesTheBoundary = i == 0 && j == edges.Count - 1;
                if (!closesTheBoundary && Meet(edges[i], edges[j]))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private List<Edge> Edges()
    {
        return _points
            .Select((point, index) => new Edge(point, _points[(index + 1) % _points.Count]))
            .ToList();
    }

    // Splits every edge wherever it can enter or leave the other boundary. Each part then lies
    // entirely inside, outside, or on the border of the other, so its middle speaks for all of it.
    // A split that was not needed changes nothing.
    private List<Coordinates> MiddlesOfPartsSplitBy(Boundary other)
    {
        var middles = new List<Coordinates>();
        foreach (var edge in Edges())
        {
            var splits = new List<double> { 0, 1 };
            foreach (var otherEdge in other.Edges())
            {
                splits.Add(NearestPlaceOn(edge, otherEdge.Start));

                var startSide = Side(edge, otherEdge.Start);
                var endSide = Side(edge, otherEdge.End);
                if (startSide * endSide < 0)
                {
                    var crossing = PointAt(otherEdge, startSide / (startSide - endSide));
                    splits.Add(NearestPlaceOn(edge, crossing));
                }
            }

            splits.Sort();
            for (var i = 1; i < splits.Count; i++)
            {
                middles.Add(PointAt(edge, (splits[i - 1] + splits[i]) / 2));
            }
        }

        return middles;
    }

    private bool HasOnBorder(Coordinates point)
    {
        return Edges().Any(edge => Distance(point, edge) <= Tolerance);
    }

    // A point is inside when a line from it towards the east crosses the border an odd number of times.
    private bool HasInside(Coordinates point)
    {
        if (HasOnBorder(point))
        {
            return false;
        }

        var crossings = Edges().Count(edge =>
            edge.Start.Latitude > point.Latitude != edge.End.Latitude > point.Latitude
            && point.Longitude < LongitudeAt(edge, point.Latitude));

        return crossings % 2 == 1;
    }

    private static bool Meet(Edge first, Edge second)
    {
        var cross = Side(first, second.Start) * Side(first, second.End) < 0
            && Side(second, first.Start) * Side(second, first.End) < 0;

        return cross
            || Distance(first.Start, second) <= Tolerance
            || Distance(first.End, second) <= Tolerance
            || Distance(second.Start, first) <= Tolerance
            || Distance(second.End, first) <= Tolerance;
    }

    // Positive on one side of the line through the edge, negative on the other, zero on the line.
    private static double Side(Edge edge, Coordinates point)
    {
        return (edge.End.Longitude - edge.Start.Longitude) * (point.Latitude - edge.Start.Latitude)
            - (edge.End.Latitude - edge.Start.Latitude) * (point.Longitude - edge.Start.Longitude);
    }

    private static double Distance(Coordinates point, Edge edge)
    {
        var nearest = PointAt(edge, NearestPlaceOn(edge, point));

        return Math.Sqrt(Math.Pow(point.Longitude - nearest.Longitude, 2) + Math.Pow(point.Latitude - nearest.Latitude, 2));
    }

    // A place on an edge is a number from 0 (its start) to 1 (its end).
    private static double NearestPlaceOn(Edge edge, Coordinates point)
    {
        var width = edge.End.Longitude - edge.Start.Longitude;
        var height = edge.End.Latitude - edge.Start.Latitude;
        var lengthSquared = width * width + height * height;
        if (lengthSquared == 0)
        {
            return 0;
        }

        var place = ((point.Longitude - edge.Start.Longitude) * width
            + (point.Latitude - edge.Start.Latitude) * height) / lengthSquared;

        return Math.Clamp(place, 0, 1);
    }

    private static Coordinates PointAt(Edge edge, double place)
    {
        return new Coordinates(
            edge.Start.Latitude + (edge.End.Latitude - edge.Start.Latitude) * place,
            edge.Start.Longitude + (edge.End.Longitude - edge.Start.Longitude) * place);
    }

    private static double LongitudeAt(Edge edge, double latitude)
    {
        var place = (latitude - edge.Start.Latitude) / (edge.End.Latitude - edge.Start.Latitude);

        return edge.Start.Longitude + place * (edge.End.Longitude - edge.Start.Longitude);
    }

    private sealed record Edge(Coordinates Start, Coordinates End);
}
