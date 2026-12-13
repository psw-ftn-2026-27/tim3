using Maps.Core;
using Maps.Core.UserPositions;
using Maps.Core.WalkingRoutes;
using Shared.Infrastructure.ExternalServices;

namespace Maps.Tests.Integration;

public sealed class FakeRoutingService : IRoutingService
{
    public static readonly LocationDto Unreachable = new(45.2490, 19.8700);

    // A route through this location finds the service unavailable, as when OSRM does not answer.
    public static readonly LocationDto OutOfService = new(45.2400, 19.8200);

    public static readonly WalkingRouteDto Route = new(
        [new LocationDto(45.2671, 19.8335), new LocationDto(45.2600, 19.8400), new LocationDto(45.2551, 19.8451)],
        2.35);

    private int _calls;

    // Broj poziva je opterećenje koje bi pravi OSRM server video; testovi keša ga porede pre i posle zahteva.
    public int Calls => _calls;

    // Kad test ovo postavi, svaki poziv nalazi servis nedostupnim iz tog razloga; BaseIntegrationTest ga vraća na null.
    public ExternalServiceUnavailableReason? DownBecause { get; set; }

    public Task<ExternalServiceResult<WalkingRouteDto>> FindWalkingRouteAsync(RouteLocations route)
    {
        Interlocked.Increment(ref _calls);
        if (DownBecause is not null)
        {
            return Task.FromResult(ExternalServiceResult<WalkingRouteDto>.Unavailable(DownBecause.Value));
        }
        if (Passes(route, OutOfService))
        {
            return Task.FromResult(ExternalServiceResult<WalkingRouteDto>.Unavailable(ExternalServiceUnavailableReason.Unavailable));
        }

        var found = Passes(route, Unreachable)
            ? ExternalServiceResult<WalkingRouteDto>.NoResult()
            : ExternalServiceResult<WalkingRouteDto>.Success(Route);
        return Task.FromResult(found);
    }

    private static bool Passes(RouteLocations route, LocationDto location)
    {
        return route.Locations.Contains(new Coordinates(location.Latitude, location.Longitude));
    }
}
