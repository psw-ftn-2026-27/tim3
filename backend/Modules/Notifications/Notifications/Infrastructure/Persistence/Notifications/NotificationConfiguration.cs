using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Notifications.Core.Notifications;

namespace Notifications.Infrastructure.Persistence.Notifications;

internal static class NotificationConfiguration
{
    public static void ConfigureNotifications(this ModelBuilder modelBuilder)
    {
        ConfigureNotification(modelBuilder.Entity<Notification>());
    }

    private static void ConfigureNotification(EntityTypeBuilder<Notification> builder)
    {
        builder.Property(notification => notification.Id).ValueGeneratedNever();
        builder.HasIndex(notification => notification.RecipientId);

        builder.OwnsOne(notification => notification.Type, type =>
        {
            type.Property(value => value.Key).HasColumnName("TypeKey").HasMaxLength(100);
        });
        builder.OwnsOne(notification => notification.Link, link =>
        {
            link.Property(value => value.Value).HasColumnName("Link");
        });
    }
}
