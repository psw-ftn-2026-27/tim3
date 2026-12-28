using Maps.Contracts;
using Maps.Core;
using Maps.Core.NeighbourhoodAuthoring;
using Maps.Core.Neighbourhoods;
using Maps.Core.UserPositioning;
using Maps.Core.UserPositions;
using Maps.Core.WalkingRoutes;
using Maps.Infrastructure.Persistence;
using Maps.Infrastructure.Persistence.Neighbourhoods;
using Maps.Infrastructure.Persistence.UserPositions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shared.Infrastructure;
using Shared.Infrastructure.Caching;
using Shared.Infrastructure.ExternalServices;

namespace Maps.Infrastructure;

public static class MapsModuleExtensions
{
    public static IServiceCollection AddMapsModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<MapsDbContext>(configuration, "maps");
        services.AddHostedService<MapsModuleInitializer>();

        services.AddExternalService<IRoutingService, OsrmRoutingService>(configuration, OsrmRoutingService.ServiceName);
        services.AddNamedCache<RouteLocations, WalkingRouteDto>(configuration, WalkingRouteCache.Name);
        services.AddLastKnownCache<RouteLocations, WalkingRouteDto>(
            configuration, WalkingRouteCache.LastKnownName, WalkingRouteCache.Name);
        services.AddSingleton<SingleFlight<RouteLocations, ExternalServiceResult<WalkingRouteDto>>>();
        services.AddSingleton<IWalkingRouteCache, WalkingRouteCache>();
        services.AddScoped<WalkingRoutesQueries>();

        services.AddExternalService<IReverseGeocodingService, NominatimReverseGeocodingService>(
            configuration, NominatimReverseGeocodingService.ServiceName);
        services.AddNamedCache<Coordinates, Place>(configuration, PlaceCache.Name);
        services.AddLastKnownCache<Coordinates, Place>(configuration, PlaceCache.LastKnownName, PlaceCache.Name);
        services.AddSingleton<SingleFlight<Coordinates, ExternalServiceResult<Place>>>();
        services.AddSingleton<IPlaceCache, PlaceCache>();

        services.AddScoped<IUserPositionRepository, UserPositionRepository>();
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<MapsDbContext>());
        services.AddScoped<IUserPositionReadRepository, UserPositionReadRepository>();
        services.AddScoped<UserPositioningService>();
        services.AddScoped<UserPositioningQueries>();
        services.AddScoped<IMapsApi, MapsApi>();

        services.AddScoped<INeighbourhoodRepository, NeighbourhoodRepository>();
        services.AddScoped<INeighbourhoodReadRepository, NeighbourhoodReadRepository>();
        services.AddScoped<NeighbourhoodAuthoringService>();
        services.AddScoped<NeighbourhoodAuthoringQueries>();

        return services;
    }
}
