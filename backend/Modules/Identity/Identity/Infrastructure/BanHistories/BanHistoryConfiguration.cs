using Identity.Core.BanHistories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Identity.Infrastructure.BanHistories;

internal static class BanHistoryConfiguration
{
    public static void ConfigureBanHistories(this ModelBuilder modelBuilder)
    {
        ConfigureHistory(modelBuilder.Entity<BanHistory>());
        ConfigureBan(modelBuilder.Entity<Ban>());
    }

    // The unique index keeps one history per user when two first bans are saved at once, and the
    // revision rejects the later of two decisions made from the same state.
    private static void ConfigureHistory(EntityTypeBuilder<BanHistory> builder)
    {
        builder.Property(history => history.Id).ValueGeneratedNever();
        builder.HasIndex(history => history.UserId).IsUnique();
        builder.Property<long>("_revision").HasColumnName("Revision").IsConcurrencyToken();

        builder.HasMany(history => history.Bans)
            .WithOne()
            .HasForeignKey("BanHistoryId")
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(history => history.Bans).UsePropertyAccessMode(PropertyAccessMode.Field);
    }

    private static void ConfigureBan(EntityTypeBuilder<Ban> builder)
    {
        builder.ToTable("Bans");
        builder.Property(ban => ban.Id).ValueGeneratedNever();
        builder.Property(ban => ban.Duration).HasConversion<string>().HasMaxLength(20);
    }
}
