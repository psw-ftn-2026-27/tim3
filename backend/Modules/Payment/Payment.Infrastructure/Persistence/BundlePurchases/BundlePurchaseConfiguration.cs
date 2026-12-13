using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Payment.Domain.BundlePurchases;

namespace Payment.Infrastructure.Persistence.BundlePurchases;

internal static class BundlePurchaseConfiguration
{
    public static void ConfigureBundlePurchases(this ModelBuilder modelBuilder)
    {
        ConfigurePurchase(modelBuilder.Entity<BundlePurchase>());
    }

    private static void ConfigurePurchase(EntityTypeBuilder<BundlePurchase> builder)
    {
        builder.Property(purchase => purchase.Id).ValueGeneratedNever();
        builder.HasIndex(purchase => new { purchase.BuyerId, purchase.BundleId }).IsUnique();
    }
}
