using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shared.Infrastructure;
using Social.Application;
using Social.Application.BlogAuthoring;
using Social.Application.BlogCommenting;
using Social.Application.BlogReading;
using Social.Application.BlogVoting;
using Social.Application.Blogs;
using Social.Application.ChronicleEntries;
using Social.Application.ClubActivity;
using Social.Application.ClubChronicle;
using Social.Application.ClubManagement;
using Social.Application.ClubMembership;
using Social.Application.ClubRoles;
using Social.Application.ClubRoster;
using Social.Application.OutingCalendar;
using Social.Application.OutingClosing;
using Social.Application.OutingParticipations;
using Social.Application.OutingPlanning;
using Social.Application.Outings;
using Social.Application.Clubs;
using Social.Application.FollowManagement;
using Social.Application.ProfileEditing;
using Social.Application.ProfileViewing;
using Social.Application.TourLinking;
using Social.Application.FollowRequesting;
using Social.Application.FollowSuggesting;
using Social.Application.Profiles;
using Social.Application.RecommendationSettings;
using Social.Contracts;
using Social.Infrastructure.Persistence;
using Social.Infrastructure.Persistence.Blogs;
using Social.Infrastructure.Persistence.ChronicleEntries;
using Social.Infrastructure.Persistence.Clubs;
using Social.Infrastructure.Persistence.OutingParticipations;
using Social.Infrastructure.Persistence.Outings;
using Social.Infrastructure.Persistence.Profiles;

namespace Social.Infrastructure;

public static class SocialModuleExtensions
{
    public static IServiceCollection AddSocialModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<SocialDbContext>(configuration, "social");
        services.AddHostedService<SocialModuleInitializer>();
        services.AddAutoMapper(mapper => mapper.AddProfile<SocialMapperProfile>());

        services.AddScoped<IBlogRepository, BlogRepository>();
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<SocialDbContext>());
        services.AddScoped<IBlogReadRepository, BlogReadRepository>();
        services.AddScoped<IClubRepository, ClubRepository>();
        services.AddScoped<IClubReadRepository, ClubReadRepository>();
        services.AddScoped<IProfileRepository, ProfileRepository>();
        services.AddScoped<IProfileReadRepository, ProfileReadRepository>();
        services.AddScoped<IChronicleEntryRepository, ChronicleEntryRepository>();
        services.AddScoped<IChronicleEntryReadRepository, ChronicleEntryReadRepository>();
        services.AddScoped<IOutingRepository, OutingRepository>();
        services.AddScoped<IOutingReadRepository, OutingReadRepository>();
        services.AddScoped<IOutingParticipationRepository, OutingParticipationRepository>();

        services.AddScoped<BlogAuthoringService>();
        services.AddScoped<BlogAuthoringQueries>();
        services.AddScoped<BlogReadingQueries>();
        services.AddScoped<TourLinkingQueries>();
        services.AddScoped<BlogCommentingService>();
        services.AddScoped<BlogVotingService>();
        services.AddScoped<ClubManagementService>();
        services.AddScoped<ClubManagementQueries>();
        services.AddScoped<ClubMembershipService>();
        services.AddScoped<ClubMembershipQueries>();
        services.AddScoped<ClubRosterService>();
        services.AddScoped<ClubRosterQueries>();
        services.AddScoped<ClubRolesService>();
        services.AddScoped<ClubChronicleService>();
        services.AddScoped<ClubChronicleQueries>();
        services.AddScoped<ClubActivityQueries>();
        services.AddScoped<OutingPlanningService>();
        services.AddScoped<OutingPlanningQueries>();
        services.AddScoped<OutingCalendarService>();
        services.AddScoped<OutingCalendarQueries>();
        services.AddScoped<OutingClosingService>();
        services.AddScoped<OutingClosingQueries>();
        services.AddScoped<FollowRequestingService>();
        services.AddScoped<FollowRequestingQueries>();
        services.AddScoped<FollowManagementService>();
        services.AddScoped<FollowManagementQueries>();
        services.AddScoped<FollowSuggestingService>();
        services.AddScoped<FollowSuggestingQueries>();
        services.AddScoped<RecommendationSettingsService>();
        services.AddScoped<RecommendationSettingsQueries>();
        services.AddScoped<ProfileEditingService>();
        services.AddScoped<ProfileEditingQueries>();
        services.AddScoped<ProfileViewingQueries>();
        services.AddScoped<ISocialApi, SocialApi>();

        return services;
    }
}
