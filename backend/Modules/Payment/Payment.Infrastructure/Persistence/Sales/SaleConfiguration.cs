using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Payment.Domain.Sales;

namespace Payment.Infrastructure.Persistence.Sales;

internal static class SaleConfiguration
{
    public static void ConfigureSales(this ModelBuilder modelBuilder)
    {
        ConfigureSale(modelBuilder.Entity<Sale>());
    }

    private static void ConfigureSale(EntityTypeBuilder<Sale> builder)
    {
        builder.Property(sale => sale.Id).ValueGeneratedNever();
        builder.OwnsOne(sale => sale.Split);
        builder.Navigation(sale => sale.Split).IsRequired();
    }
}
