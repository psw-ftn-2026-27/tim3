using Maps.Core.WalkingRoutes;

namespace Maps.Core;

public interface IWalkingRouteCache
{
    WalkingRouteDto? Find(RouteLocations route);

    // The route the routing service last found, kept longer than a fresh one, for when it cannot answer.
    WalkingRouteDto? FindLastKnown(RouteLocations route);

    // Keeps the route both as fresh and as the last known one.
    void Store(RouteLocations route, WalkingRouteDto walkingRoute);
}
