using Microsoft.EntityFrameworkCore;
using Notifications.Core;
using Notifications.Core.Notifications;
using Notifications.Infrastructure.Persistence.Notifications;

namespace Notifications.Infrastructure.Persistence;

internal sealed class NotificationsDbContext : DbContext, IUnitOfWork
{
    public NotificationsDbContext(DbContextOptions<NotificationsDbContext> options) : base(options) { }

    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.HasDefaultSchema("notifications");
        builder.ConfigureNotifications();
    }
}
