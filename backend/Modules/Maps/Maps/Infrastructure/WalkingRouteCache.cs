using Maps.Core;
using Maps.Core.WalkingRoutes;
using Shared.Infrastructure.Caching;

namespace Maps.Infrastructure;

internal sealed class WalkingRouteCache : IWalkingRouteCache
{
    public const string Name = "WalkingRoutes";
    public const string LastKnownName = "WalkingRoutesLastKnown";

    private readonly NamedCache<RouteLocations, WalkingRouteDto> _cache;
    private readonly NamedCache<RouteLocations, LastKnown<WalkingRouteDto>> _lastKnown;

    public WalkingRouteCache(
        NamedCache<RouteLocations, WalkingRouteDto> cache,
        NamedCache<RouteLocations, LastKnown<WalkingRouteDto>> lastKnown)
    {
        _cache = cache;
        _lastKnown = lastKnown;
    }

    public WalkingRouteDto? Find(RouteLocations route)
    {
        return _cache.Find(route);
    }

    public WalkingRouteDto? FindLastKnown(RouteLocations route)
    {
        return _lastKnown.Find(route)?.Value;
    }

    public void Store(RouteLocations route, WalkingRouteDto walkingRoute)
    {
        _cache.Store(route, walkingRoute);
        _lastKnown.Store(route, new LastKnown<WalkingRouteDto>(walkingRoute));
    }
}
