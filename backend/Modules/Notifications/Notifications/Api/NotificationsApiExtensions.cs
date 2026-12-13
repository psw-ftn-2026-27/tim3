using Microsoft.Extensions.DependencyInjection;

namespace Notifications.Api;

public static class NotificationsApiExtensions
{
    public static IMvcBuilder AddNotificationsControllers(this IMvcBuilder mvc)
    {
        return mvc.AddApplicationPart(typeof(NotificationsApiExtensions).Assembly);
    }
}
