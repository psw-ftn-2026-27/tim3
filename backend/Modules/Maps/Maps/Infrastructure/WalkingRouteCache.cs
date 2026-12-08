using Maps.Core;
using Maps.Core.WalkingRoutes;
using Shared.Infrastructure.Caching;

namespace Maps.Infrastructure;

internal sealed class WalkingRouteCache : IWalkingRouteCache
{
    public const string Name = "WalkingRoutes";

    private readonly NamedCache<RouteLocations, WalkingRouteDto> _cache;

    public WalkingRouteCache(NamedCache<RouteLocations, WalkingRouteDto> cache)
    {
        _cache = cache;
    }

    public WalkingRouteDto? Find(RouteLocations route)
    {
        return _cache.Find(route);
    }

    public void Store(RouteLocations route, WalkingRouteDto walkingRoute)
    {
        _cache.Store(route, walkingRoute);
    }
}
