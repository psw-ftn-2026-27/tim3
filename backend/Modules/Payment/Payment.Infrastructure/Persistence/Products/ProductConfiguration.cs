using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Payment.Domain.Products;

namespace Payment.Infrastructure.Persistence.Products;

internal static class ProductConfiguration
{
    public static void ConfigureProducts(this ModelBuilder modelBuilder)
    {
        ConfigureProduct(modelBuilder.Entity<Product>());
    }

    private static void ConfigureProduct(EntityTypeBuilder<Product> builder)
    {
        builder.Property(product => product.Id).ValueGeneratedNever();
        builder.Property<long>("_partnerCampaignRevision").HasColumnName("PartnerCampaignRevision").IsConcurrencyToken();
        // A tour product has no BundleId, so null must compare equal for uniqueness.
        builder.HasIndex(product => new { product.TourId, product.BundleId })
            .IsUnique()
            .AreNullsDistinct(false);
        builder.OwnsOne(product => product.TrialOffer);
    }
}
