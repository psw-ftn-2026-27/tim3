using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Payment.Domain.Bundles;

namespace Payment.Infrastructure.Persistence.Bundles;

internal static class BundleConfiguration
{
    public static void ConfigureBundles(this ModelBuilder modelBuilder)
    {
        ConfigureBundle(modelBuilder.Entity<Bundle>());
    }

    private static void ConfigureBundle(EntityTypeBuilder<Bundle> builder)
    {
        builder.Property(bundle => bundle.Id).ValueGeneratedNever();
        builder.Property<long>("_revision").HasColumnName("Revision").IsConcurrencyToken();
        builder.HasIndex(bundle => bundle.AuthorId);
        builder.Ignore(bundle => bundle.ProductIds);
        builder.PrimitiveCollection<List<Guid>>("_productIds")
            .HasColumnName("ProductIds")
            .HasDefaultValueSql("'{}'::uuid[]");
    }
}
