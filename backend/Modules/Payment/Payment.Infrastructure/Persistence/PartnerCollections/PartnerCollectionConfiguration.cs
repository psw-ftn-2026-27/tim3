using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Payment.Domain.PartnerCollections;

namespace Payment.Infrastructure.Persistence.PartnerCollections;

internal static class PartnerCollectionConfiguration
{
    public static void ConfigurePartnerCollections(this ModelBuilder modelBuilder)
    {
        ConfigurePartnerCollection(modelBuilder.Entity<PartnerCollection>());
    }

    private static void ConfigurePartnerCollection(EntityTypeBuilder<PartnerCollection> builder)
    {
        builder.Property(collection => collection.Id).ValueGeneratedNever();
        builder.Property<long>("_revision").HasColumnName("Revision").IsConcurrencyToken();
        builder.Property(collection => collection.Status).HasConversion<string>();
        builder.HasIndex(collection => collection.PartnerId);
        builder.HasIndex(collection => collection.PublicCode).IsUnique();
        builder.Ignore(collection => collection.ProductIds);
        builder.PrimitiveCollection<List<Guid>>("_productIds")
            .HasColumnName("ProductIds")
            .HasDefaultValueSql("'{}'::uuid[]");
    }
}
