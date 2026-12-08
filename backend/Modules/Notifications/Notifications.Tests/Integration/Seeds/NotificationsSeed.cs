namespace Notifications.Tests.Integration.Seeds;

internal static class NotificationsSeed
{
    public static object[] All => [.. NotificationSeed.All, .. NotificationPreferenceSeed.All];
}
