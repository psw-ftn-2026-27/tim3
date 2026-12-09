using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shared.Infrastructure.Caching;
using Shared.Infrastructure.ExternalServices;
using Weather.Contracts;
using Weather.Core;

namespace Weather.Infrastructure;

public static class WeatherModuleExtensions
{
    public static IServiceCollection AddWeatherModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddExternalService<IForecastService, OpenMeteoForecastService>(
            configuration, OpenMeteoForecastService.ServiceName);
        services.AddNamedCache<Coordinates, Forecast>(configuration, ForecastCache.Name);
        services.AddLastKnownCache<Coordinates, Forecast>(configuration, ForecastCache.LastKnownName, ForecastCache.Name);
        services.AddSingleton<SingleFlight<Coordinates, ExternalServiceResult<Forecast>>>();
        services.AddSingleton<IForecastCache, ForecastCache>();

        services.AddScoped<IWeatherApi, WeatherApi>();

        return services;
    }
}
