using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using Maps.Core;
using Maps.Core.WalkingRoutes;
using Shared.Infrastructure.ExternalServices;

namespace Maps.Infrastructure;

// The address, User-Agent, timeouts and the limit of one request per second live in
// ExternalServices:Osrm in Host.Api/appsettings.json; the protected HttpClient comes from the
// shared support (AddExternalService).
internal sealed class OsrmRoutingService : IRoutingService
{
    public const string ServiceName = "Osrm";

    private const double MetresPerKilometre = 1000;

    private readonly HttpClient _http;

    public OsrmRoutingService(HttpClient http)
    {
        _http = http;
    }

    public Task<ExternalServiceResult<WalkingRouteDto>> FindWalkingRouteAsync(RouteLocations route)
    {
        var coordinates = string.Join(";", route.Locations.Select(ToOsrmCoordinate));
        return ExternalServiceCall.GetAsync(_http, $"{coordinates}?overview=full&geometries=geojson", ReadRouteAsync);
    }

    private static async Task<ExternalServiceResult<WalkingRouteDto>> ReadRouteAsync(HttpResponseMessage response)
    {
        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            // OSRM javlja da puta nema statusom 400 i kodom NoRoute (nema puta) ili NoSegment
            // (lokacija je predaleko od ijedne staze). Svaki drugi neuspeh je greška servisa.
            var error = await response.Content.ReadFromJsonAsync<OsrmResponse>();
            if (error?.Code is "NoRoute" or "NoSegment")
            {
                return ExternalServiceResult<WalkingRouteDto>.NoResult();
            }
        }
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<OsrmResponse>();
        var found = body?.Routes?.FirstOrDefault();
        if (body?.Code != "Ok" || found is null)
        {
            return ExternalServiceResult<WalkingRouteDto>.NoResult();
        }

        // An answer that says Ok but lacks the line, or has a point without both coordinates, is
        // broken the same way as one that is not JSON, so the service counts as unavailable.
        var coordinates = found.Geometry?.Coordinates;
        if (coordinates is null || coordinates.Count == 0
            || coordinates.Any(coordinate => coordinate is not { Length: >= 2 }))
        {
            return ExternalServiceResult<WalkingRouteDto>.Unavailable(ExternalServiceUnavailableReason.Unavailable);
        }

        var points = coordinates
            .Select(coordinate => new LocationDto(coordinate[1], coordinate[0]))
            .ToList();
        return ExternalServiceResult<WalkingRouteDto>.Success(new WalkingRouteDto(points, found.Distance / MetresPerKilometre));
    }

    private static string ToOsrmCoordinate(LocationDto location) =>
        string.Create(CultureInfo.InvariantCulture, $"{location.Longitude},{location.Latitude}");

    private sealed record OsrmResponse(string Code, List<OsrmRoute>? Routes);

    private sealed record OsrmRoute(double Distance, OsrmGeometry? Geometry);

    private sealed record OsrmGeometry(List<double[]>? Coordinates);
}
