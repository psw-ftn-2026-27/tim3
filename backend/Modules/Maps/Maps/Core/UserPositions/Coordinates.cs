using Shared.Domain.Exceptions;

namespace Maps.Core.UserPositions;

public sealed record Coordinates
{
    public double Latitude { get; private init; }
    public double Longitude { get; private init; }

    private Coordinates() { }

    public Coordinates(double latitude, double longitude)
    {
        // NaN is no number at all, so it is never in range, although it compares false to both bounds.
        if (double.IsNaN(latitude) || latitude < -90 || latitude > 90)
        {
            throw new DomainException("A latitude must be between -90 and 90.");
        }
        if (double.IsNaN(longitude) || longitude < -180 || longitude > 180)
        {
            throw new DomainException("A longitude must be between -180 and 180.");
        }

        Latitude = latitude;
        Longitude = longitude;
    }
}
