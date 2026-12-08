using Identity.Contracts;
using Identity.Core;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shared.Infrastructure;
using Shared.Infrastructure.Caching;

namespace Identity.Infrastructure;

public static class IdentityModuleExtensions
{
    public static IServiceCollection AddIdentityModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<IdentityModuleDbContext>(configuration, "identity");
        services.Configure<JwtSettings>(configuration.GetSection("Jwt"));
        services.AddScoped<JwtTokenFactory>();
        services.AddNamedCache<Guid, string>(configuration, DisplayNameCache.Name);
        services.AddSingleton<IDisplayNameCache, DisplayNameCache>();
        services.AddScoped<IIdentityApi, IdentityApi>();
        services.AddHostedService<IdentityModuleInitializer>();

        services.AddIdentityCore<ApplicationUser>(options => options.User.RequireUniqueEmail = true)
            .AddRoles<IdentityRole<Guid>>()
            .AddUserValidator<UniqueDisplayNameValidator>()
            .AddEntityFrameworkStores<IdentityModuleDbContext>();

        return services;
    }
}
