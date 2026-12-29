using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Notifications.Contracts;
using Notifications.Core;
using Notifications.Core.NotificationInbox;
using Notifications.Core.Notifications;
using Notifications.Core.NotificationSending;
using Notifications.Core.NotificationSettings;
using Notifications.Core.NotificationPreferences;
using Notifications.Infrastructure.Delivery;
using Notifications.Infrastructure.Persistence;
using Notifications.Infrastructure.Persistence.Notifications;
using Notifications.Infrastructure.Persistence.NotificationPreferences;
using Shared.Infrastructure;

namespace Notifications.Infrastructure;

public static class NotificationsModuleExtensions
{
    public static IServiceCollection AddNotificationsModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<NotificationsDbContext>(configuration, "notifications");
        services.AddHostedService<NotificationsModuleInitializer>();

        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<INotificationReadRepository, NotificationReadRepository>();
        services.AddScoped<INotificationPreferenceRepository, NotificationPreferenceRepository>();
        services.AddScoped<INotificationPreferenceReadRepository, NotificationPreferenceReadRepository>();
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<NotificationsDbContext>());
        services.AddScoped<NotificationInboxService>();
        services.AddScoped<NotificationInboxQueries>();
        services.AddScoped<NotificationSettingsService>();
        services.AddScoped<NotificationSettingsQueries>();
        services.AddScoped<INotificationsApi, NotificationsApi>();
        services.AddSingleton<INotificationDelivery, SignalRNotificationDelivery>();
        services.AddSingleton<OpenConnections>();
        services.AddSingleton<IOpenConnections>(provider => provider.GetRequiredService<OpenConnections>());

        return services;
    }
}
