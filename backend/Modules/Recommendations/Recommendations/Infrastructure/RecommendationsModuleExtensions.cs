using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Recommendations.Contracts;
using Recommendations.Core;
using Recommendations.Core.GraphBuilding;
using Recommendations.Core.Preferences;
using Recommendations.Core.UserGraph;
using Recommendations.Infrastructure.Graph;
using Recommendations.Infrastructure.Persistence;
using Recommendations.Infrastructure.Persistence.Preferences;
using Shared.Infrastructure;

namespace Recommendations.Infrastructure;

public static class RecommendationsModuleExtensions
{
    public static IServiceCollection AddRecommendationsModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<RecommendationsDbContext>(configuration, "recommendations");
        services.AddHostedService<RecommendationsModuleInitializer>();

        services.AddScoped<IRecommendationPreferencesRepository, RecommendationPreferencesRepository>();
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<RecommendationsDbContext>());
        services.AddScoped<IRecommendationsApi, RecommendationsApi>();
        services.AddScoped<UserCandidateQueries>();
        services.AddScoped<UserConnectionQueries>();
        services.AddScoped<TourCandidateQueries>();
        services.AddScoped<PreferencesService>();
        services.AddScoped<GraphBuildingService>();

        services.Configure<Neo4jOptions>(configuration.GetSection("Neo4j"));
        services.AddSingleton<Neo4jConnection>();
        services.AddSingleton<IUserGraph, Neo4jUserGraph>();
        services.AddSingleton<IUserGraphWriter, Neo4jUserGraphWriter>();
        services.AddSingleton<GraphRefreshSignal>();
        services.AddOptions<GraphRefreshOptions>()
            .Bind(configuration.GetSection("Recommendations:GraphRefresh"))
            .Validate(options => options.Interval > TimeSpan.Zero, "Recommendations:GraphRefresh:Interval must be positive.")
            .Validate(options => options.Delay >= TimeSpan.Zero, "Recommendations:GraphRefresh:Delay must not be negative.")
            .ValidateOnStart();
        services.AddHostedService<GraphRefreshJob>();

        return services;
    }
}
