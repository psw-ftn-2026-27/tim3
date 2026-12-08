using Administration.Core;
using Administration.Core.CacheAdministration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Administration.Infrastructure;

public static class AdministrationModuleExtensions
{
    public static IServiceCollection AddAdministrationModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<IServerCaches, ServerCaches>();

        services.AddScoped<CacheAdministrationService>();
        services.AddScoped<CacheAdministrationQueries>();

        return services;
    }
}
