using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Payment.Domain.Subscriptions;

namespace Payment.Infrastructure.Persistence.Subscriptions;

internal static class SubscriptionPricesConfiguration
{
    // The starting prices, written by the migration, because the subscription page needs a row.
    private static readonly Guid StartingPricesId = Guid.Parse("5b1c2a64-7d0e-4f3a-9c8e-1a2b3c4d5e6f");

    public static void ConfigureSubscriptionPrices(this ModelBuilder modelBuilder)
    {
        ConfigurePrices(modelBuilder.Entity<SubscriptionPrices>());
    }

    private static void ConfigurePrices(EntityTypeBuilder<SubscriptionPrices> builder)
    {
        builder.Property(prices => prices.Id).ValueGeneratedNever();
        builder.Property<long>("_revision").HasColumnName("Revision").IsConcurrencyToken();
        builder.HasData(new { Id = StartingPricesId, RareInEc = 50, EpicInEc = 150, _revision = 0L });
    }
}
