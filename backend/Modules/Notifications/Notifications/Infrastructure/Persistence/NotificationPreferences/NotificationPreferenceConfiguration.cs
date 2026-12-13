using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Notifications.Core.NotificationPreferences;

namespace Notifications.Infrastructure.Persistence.NotificationPreferences;

internal static class NotificationPreferenceConfiguration
{
    public static void ConfigureNotificationPreferences(this ModelBuilder modelBuilder)
    {
        ConfigureNotificationPreference(modelBuilder.Entity<NotificationPreference>());
    }

    private static void ConfigureNotificationPreference(EntityTypeBuilder<NotificationPreference> builder)
    {
        builder.Property(preference => preference.Id).ValueGeneratedNever();
        // One record per user (P4).
        builder.HasIndex(preference => preference.UserId).IsUnique();

        // The aggregate exposes only a read-only view, so EF reads and writes the private list.
        builder.Ignore(preference => preference.DisabledTypeKeys);
        builder.PrimitiveCollection<List<string>>("_disabledTypeKeys")
            .HasColumnName("DisabledTypeKeys")
            .HasDefaultValueSql("'{}'::text[]");
    }
}
