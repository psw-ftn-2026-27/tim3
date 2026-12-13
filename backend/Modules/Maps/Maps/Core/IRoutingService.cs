using Maps.Core.WalkingRoutes;
using Shared.Infrastructure.ExternalServices;

namespace Maps.Core;

public interface IRoutingService
{
    Task<ExternalServiceResult<WalkingRouteDto>> FindWalkingRouteAsync(RouteLocations route);
}
