using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Payment.Domain.Subscriptions;

namespace Payment.Infrastructure.Persistence.Subscriptions;

internal static class SubscriptionConfiguration
{
    public static void ConfigureSubscriptions(this ModelBuilder modelBuilder)
    {
        ConfigureSubscription(modelBuilder.Entity<Subscription>());
        ConfigurePeriod(modelBuilder.Entity<SubscriptionPeriod>());
    }

    private static void ConfigureSubscription(EntityTypeBuilder<Subscription> builder)
    {
        builder.Property(subscription => subscription.Id).ValueGeneratedNever();
        builder.HasIndex(subscription => subscription.BuyerId).IsUnique();
        builder.Property<long>("_revision").HasColumnName("Revision").IsConcurrencyToken();
        builder.Property(subscription => subscription.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(subscription => subscription.RenewsAs).HasConversion<string>().HasMaxLength(10);

        builder.HasMany(subscription => subscription.Periods)
            .WithOne()
            .HasForeignKey("SubscriptionId")
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(subscription => subscription.Periods).UsePropertyAccessMode(PropertyAccessMode.Field);
    }

    private static void ConfigurePeriod(EntityTypeBuilder<SubscriptionPeriod> builder)
    {
        builder.ToTable("SubscriptionPeriods");
        builder.Property(period => period.Id).ValueGeneratedNever();
        builder.Property(period => period.Tier).HasConversion<string>().HasMaxLength(10);
        builder.OwnsOne(period => period.Term);
        builder.Navigation(period => period.Term).IsRequired();
    }
}
