using Maps.Core;
using Maps.Core.WalkingRoutes;

namespace Maps.Tests.Integration;

public sealed class FakeRoutingService : IRoutingService
{
    public static readonly LocationDto Unreachable = new(45.2490, 19.8700);

    public static readonly WalkingRouteDto Route = new(
        [new LocationDto(45.2671, 19.8335), new LocationDto(45.2600, 19.8400), new LocationDto(45.2551, 19.8451)],
        2.35);

    private int _calls;

    // Broj poziva je opterećenje koje bi pravi OSRM server video; testovi keša ga porede pre i posle zahteva.
    public int Calls => _calls;

    public Task<WalkingRouteDto?> FindWalkingRouteAsync(RouteLocations route)
    {
        Interlocked.Increment(ref _calls);
        var found = route.Locations.Contains(Unreachable) ? null : Route;
        return Task.FromResult(found);
    }
}
