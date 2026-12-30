using Identity.Contracts;
using Identity.Core;
using Identity.Core.AccountBanning;
using Identity.Core.BanHistories;
using Identity.Core.GoogleSignIn;
using Identity.Core.SessionManagement;
using Identity.Core.Sessions;
using Identity.Infrastructure.BanHistories;
using Identity.Infrastructure.Sessions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shared.Infrastructure;
using Shared.Infrastructure.Caching;
using Shared.Infrastructure.ExternalServices;

namespace Identity.Infrastructure;

public static class IdentityModuleExtensions
{
    public static IServiceCollection AddIdentityModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<IdentityModuleDbContext>(configuration, "identity");
        services.Configure<JwtSettings>(configuration.GetSection("Jwt"));
        services.AddScoped<JwtTokenFactory>();
        services.AddScoped<ISessionRepository, SessionRepository>();
        services.AddScoped<IBanHistoryRepository, BanHistoryRepository>();
        services.AddScoped<IBanHistoryReadRepository, BanHistoryReadRepository>();
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<IdentityModuleDbContext>());
        services.AddScoped<SessionManagementService>();
        services.AddScoped<AccountBanningService>();
        services.AddScoped<AccountBanningQueries>();
        services.AddScoped<AccountEmails>();
        services.Configure<GoogleSignInSettings>(configuration.GetSection("GoogleSignIn"));
        services.AddExternalService<IGoogleCredentialVerifier, GoogleCredentialVerifier>(
            configuration, GoogleCredentialVerifier.ServiceName);
        services.AddScoped<GoogleSignInService>();
        services.AddOptions<AccountLinkSettings>()
            .Bind(configuration.GetSection("AccountLinks"))
            .Validate(settings => Uri.TryCreate(settings.ClientUrl, UriKind.Absolute, out _),
                "AccountLinks:ClientUrl must be the absolute address of the client application.")
            .ValidateOnStart();
        services.AddNamedCache<Guid, string>(configuration, DisplayNameCache.Name);
        services.AddSingleton<IDisplayNameCache, DisplayNameCache>();
        services.AddScoped<IIdentityApi, IdentityApi>();
        services.AddHostedService<IdentityModuleInitializer>();

        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Tokens.PasswordResetTokenProvider = PasswordResetTokenProvider.ProviderName;
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddUserValidator<UniqueDisplayNameValidator>()
            .AddEntityFrameworkStores<IdentityModuleDbContext>()
            .AddTokenProvider<DataProtectorTokenProvider<ApplicationUser>>(TokenOptions.DefaultProvider)
            .AddTokenProvider<PasswordResetTokenProvider>(PasswordResetTokenProvider.ProviderName);
        // Confirmation links use the library's default provider.
        services.Configure<DataProtectionTokenProviderOptions>(options => options.TokenLifespan = TimeSpan.FromHours(24));

        return services;
    }
}
