using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Payment.Domain.PartnerSales;
using Payment.Domain.TourPurchases;

namespace Payment.Infrastructure.Persistence.PartnerSales;

internal static class PartnerSaleConfiguration
{
    public static void ConfigurePartnerSales(this ModelBuilder modelBuilder)
    {
        ConfigureSale(modelBuilder.Entity<PartnerSale>());
    }

    private static void ConfigureSale(EntityTypeBuilder<PartnerSale> builder)
    {
        builder.Property(sale => sale.Id).ValueGeneratedNever();
        builder.HasIndex(sale => sale.PurchaseTokenId).IsUnique();
        builder.HasOne<TourPurchaseToken>().WithOne().HasForeignKey<PartnerSale>(sale => sale.PurchaseTokenId);
    }
}
