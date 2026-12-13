using Games.Application;
using Games.Application.ExperienceCount;
using Games.Application.ExperienceProgress;
using Games.Application.ExplorerExperiences;
using Games.Application.LocationChallengeAuthoring;
using Games.Application.LocationChallengeParticipations;
using Games.Application.LocationChallenges;
using Games.Application.LocationChallengeSolving;
using Games.Application.PersonalGoals;
using Games.Application.QuizAuthoring;
using Games.Application.QuizLifecycle;
using Games.Application.QuizParticipations;
using Games.Application.QuizPlaying;
using Games.Application.Quizzes;
using Games.Application.SocialChallengeAuthoring;
using Games.Application.SocialChallengeExecutions;
using Games.Application.SocialChallengeLifecycle;
using Games.Application.SocialChallengePlaying;
using Games.Application.SocialChallenges;
using Games.Application.ThematicChallengeAuthoring;
using Games.Application.ThematicChallengeLifecycle;
using Games.Application.ThematicChallengeParticipations;
using Games.Application.ThematicChallenges;
using Games.Application.ThematicChallengeSolving;
using Games.Domain.ExplorerExperiences;
using Games.Domain.LocationChallenges;
using Games.Domain.PersonalGoals;
using Games.Domain.QuizParticipations;
using Games.Domain.SocialChallengeExecutions;
using Games.Domain.ThematicChallengeParticipations;
using Games.Domain.ThematicChallenges;
using Games.Infrastructure.Persistence;
using Games.Infrastructure.Persistence.ExplorerExperiences;
using Games.Infrastructure.Persistence.LocationChallengeParticipations;
using Games.Infrastructure.Persistence.LocationChallenges;
using Games.Infrastructure.Persistence.PersonalGoals;
using Games.Infrastructure.Persistence.QuizParticipations;
using Games.Infrastructure.Persistence.Quizzes;
using Games.Infrastructure.Persistence.SocialChallengeExecutions;
using Games.Infrastructure.Persistence.SocialChallenges;
using Games.Infrastructure.Persistence.ThematicChallengeParticipations;
using Games.Infrastructure.Persistence.ThematicChallenges;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shared.Infrastructure;

namespace Games.Infrastructure;

public static class GamesModuleExtensions
{
    public static IServiceCollection AddGamesModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<GamesDbContext>(configuration, "games");
        services.AddHostedService<GamesModuleInitializer>();
        services.AddAutoMapper(mapper => mapper.AddProfile<GamesMapperProfile>());

        services.AddScoped<IQuizRepository, QuizRepository>();
        services.AddScoped<ISocialChallengeRepository, SocialChallengeRepository>();
        services.AddScoped<ILocationChallengeRepository, LocationChallengeRepository>();
        services.AddScoped<ILocationChallengeParticipationRepository, LocationChallengeParticipationRepository>();
        services.AddScoped<IQuizParticipationRepository, QuizParticipationRepository>();
        services.AddScoped<ISocialChallengeExecutionRepository, SocialChallengeExecutionRepository>();
        services.AddScoped<IThematicChallengeRepository, ThematicChallengeRepository>();
        services.AddScoped<IExplorerExperienceRepository, ExplorerExperienceRepository>();
        services.AddScoped<IPersonalGoalRepository, PersonalGoalRepository>();
        services.AddScoped<IThematicChallengeParticipationRepository, ThematicChallengeParticipationRepository>();
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<GamesDbContext>());
        services.AddScoped<IQuizReadRepository, QuizReadRepository>();
        services.AddScoped<ISocialChallengeReadRepository, SocialChallengeReadRepository>();
        services.AddScoped<ILocationChallengeReadRepository, LocationChallengeReadRepository>();
        services.AddScoped<ILocationChallengeParticipationReadRepository, LocationChallengeParticipationReadRepository>();
        services.AddScoped<IThematicChallengeReadRepository, ThematicChallengeReadRepository>();
        services.AddScoped<IQuizParticipationReadRepository, QuizParticipationReadRepository>();
        services.AddScoped<ISocialChallengeExecutionReadRepository, SocialChallengeExecutionReadRepository>();
        services.AddScoped<IExplorerExperienceReadRepository, ExplorerExperienceReadRepository>();
        services.AddScoped<IThematicChallengeParticipationReadRepository, ThematicChallengeParticipationReadRepository>();
        services.AddScoped<IThematicChallengePlayReadRepository, ThematicChallengePlayReadRepository>();

        services.AddScoped<ThematicChallengeChainGuard>();
        services.AddScoped<ThematicChallengeChainLoader>();
        services.AddScoped<EarlierExperienceSum>();
        services.AddScoped<ExplorerExperienceLoader>();
        services.AddScoped<ExperienceGainsLoader>();
        services.AddScoped<QuizAuthoringService>();
        services.AddScoped<QuizAuthoringQueries>();
        services.AddScoped<QuizLifecycleService>();
        services.AddScoped<SocialChallengeAuthoringService>();
        services.AddScoped<SocialChallengeAuthoringQueries>();
        services.AddScoped<SocialChallengeLifecycleService>();
        services.AddScoped<LocationChallengeAuthoringService>();
        services.AddScoped<LocationChallengeAuthoringQueries>();
        services.AddScoped<ThematicChallengePlay>();
        services.AddScoped<LocationChallengeHunt>();
        services.AddScoped<LocationChallengeSolvingService>();
        services.AddScoped<LocationChallengeSolvingQueries>();
        services.AddScoped<QuizPlay>();
        services.AddScoped<QuizPlayingService>();
        services.AddScoped<QuizPlayingQueries>();
        services.AddScoped<SocialChallengePlay>();
        services.AddScoped<SocialChallengeDeactivation>();
        services.AddScoped<SocialChallengePlayingService>();
        services.AddScoped<SocialChallengePlayingQueries>();
        services.AddScoped<ThematicChallengeAuthoringService>();
        services.AddScoped<ThematicChallengeAuthoringQueries>();
        services.AddScoped<ThematicChallengePublishing>();
        services.AddScoped<ThematicChallengeLifecycleService>();
        services.AddScoped<ThematicChallengeSolvingService>();
        services.AddScoped<ThematicChallengeSolvingQueries>();
        services.AddScoped<ExperienceCountQueries>();
        services.AddScoped<ExperienceRecord>();
        services.AddScoped<ExperienceProgressQueries>();
        services.AddScoped<GoalSetting>();
        services.AddScoped<GoalStatistics>();
        services.AddScoped<PersonalGoalsService>();
        services.AddScoped<PersonalGoalsQueries>();

        return services;
    }
}
