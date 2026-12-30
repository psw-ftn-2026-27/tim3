using Exploration.Application;
using Exploration.Application.AudioGuideAuthoring;
using Exploration.Application.AudioGuides;
using Exploration.Application.Reviews;
using Exploration.Application.TourAuthoring;
using Exploration.Application.TourBrowsing;
using Exploration.Application.TourExecuting;
using Exploration.Application.TourExecutions;
using Exploration.Application.TourReviewing;
using Exploration.Application.Tours;
using Exploration.Application.TourSuggesting;
using Exploration.Application.TrialOffering;
using Exploration.Application.VisitPlanning;
using Exploration.Contracts;
using Exploration.Domain.AudioGuides;
using Exploration.Domain.Reviews;
using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using Exploration.Infrastructure.Persistence;
using Exploration.Infrastructure.Persistence.AudioGuides;
using Exploration.Infrastructure.Persistence.Reviews;
using Exploration.Infrastructure.Persistence.TourExecutions;
using Exploration.Infrastructure.Persistence.Tours;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shared.Infrastructure;

namespace Exploration.Infrastructure;

public static class ExplorationModuleExtensions
{
    public static IServiceCollection AddExplorationModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<ExplorationDbContext>(configuration, "exploration");
        services.AddHostedService<ExplorationModuleInitializer>();
        services.AddAutoMapper(mapper => mapper.AddProfile<ExplorationMapperProfile>());

        services.AddScoped<ITourRepository, TourRepository>();
        services.AddScoped<ITourExecutionRepository, TourExecutionRepository>();
        services.AddScoped<IReviewRepository, ReviewRepository>();
        services.AddScoped<IAudioGuideRepository, AudioGuideRepository>();
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<ExplorationDbContext>());
        services.AddScoped<ITourReadRepository, TourReadRepository>();
        services.AddScoped<ITourExecutionReadRepository, TourExecutionReadRepository>();
        services.AddScoped<IReviewReadRepository, ReviewReadRepository>();
        services.AddScoped<IAudioGuideReadRepository, AudioGuideReadRepository>();

        services.AddScoped<TourAuthoringService>();
        services.AddScoped<TourAuthoringQueries>();
        services.AddScoped<TourBrowsingQueries>();
        services.AddScoped<TourStart>();
        services.AddScoped<TourProgress>();
        services.AddScoped<ReviewPolicy>();
        services.AddScoped<TourExecutingService>();
        services.AddScoped<TourExecutingQueries>();
        services.AddScoped<TourReviewingService>();
        services.AddScoped<TourReviewingQueries>();
        services.AddScoped<TrialOfferingService>();
        services.AddScoped<AudioGuidePolicy>();
        services.AddScoped<AudioGuideAuthoringService>();
        services.AddScoped<AudioGuideAuthoringQueries>();
        services.AddScoped<NextTourPolicy>();
        services.AddScoped<TourSuggestingService>();
        services.AddScoped<TourSuggestingQueries>();
        services.AddScoped<VisitPlanningQueries>();

        services.AddScoped<IExplorationApi, ExplorationApi>();

        return services;
    }
}
