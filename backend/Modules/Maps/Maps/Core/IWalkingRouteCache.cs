using Maps.Core.WalkingRoutes;

namespace Maps.Core;

public interface IWalkingRouteCache
{
    WalkingRouteDto? Find(RouteLocations route);

    void Store(RouteLocations route, WalkingRouteDto walkingRoute);
}
