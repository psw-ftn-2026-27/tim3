using Shared.Domain.Exceptions;

namespace Payment.Domain.Bundles;

public sealed class BundleSearchArea
{
    private const double EarthRadiusInMetres = 6_371_000;

    private readonly double _latitude;
    private readonly double _longitude;
    private readonly double _radiusInMetres;

    private BundleSearchArea(double latitude, double longitude, double radiusInMetres)
    {
        if (!double.IsFinite(latitude) || latitude is < -90 or > 90
            || !double.IsFinite(longitude) || longitude is < -180 or > 180)
        {
            throw new DomainException("Enter a latitude between -90 and 90 and a longitude between -180 and 180.");
        }

        if (!double.IsFinite(radiusInMetres) || radiusInMetres <= 0)
        {
            throw new DomainException("Enter a search radius greater than zero.");
        }

        _latitude = latitude;
        _longitude = longitude;
        _radiusInMetres = radiusInMetres;
    }

    public static BundleSearchArea? FromOptionalFilter(double? latitude, double? longitude, double? radiusInMetres)
    {
        if (latitude is null && longitude is null && radiusInMetres is null)
        {
            return null;
        }

        if (latitude is null || longitude is null || radiusInMetres is null)
        {
            throw new DomainException("Location search requires both coordinates and a radius.");
        }

        return new BundleSearchArea(latitude.Value, longitude.Value, radiusInMetres.Value);
    }

    public bool ContainsAny(IEnumerable<(double Latitude, double Longitude)> tourStarts)
    {
        return tourStarts.Any(point => DistanceTo(point.Latitude, point.Longitude) <= _radiusInMetres);
    }

    private double DistanceTo(double latitude, double longitude)
    {
        var latitudeDelta = ToRadians(latitude - _latitude);
        var longitudeDelta = ToRadians(longitude - _longitude);
        var a = Math.Pow(Math.Sin(latitudeDelta / 2), 2)
            + Math.Cos(ToRadians(_latitude)) * Math.Cos(ToRadians(latitude))
            * Math.Pow(Math.Sin(longitudeDelta / 2), 2);
        return 2 * EarthRadiusInMetres * Math.Asin(Math.Sqrt(Math.Clamp(a, 0, 1)));
    }

    private static double ToRadians(double degrees) => degrees * Math.PI / 180;
}
