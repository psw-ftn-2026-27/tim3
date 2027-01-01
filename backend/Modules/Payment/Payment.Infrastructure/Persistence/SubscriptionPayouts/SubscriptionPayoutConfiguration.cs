using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Payment.Domain.SubscriptionPayouts;

namespace Payment.Infrastructure.Persistence.SubscriptionPayouts;

internal static class SubscriptionPayoutConfiguration
{
    public static void ConfigureSubscriptionPayouts(this ModelBuilder modelBuilder)
    {
        ConfigurePayout(modelBuilder.Entity<SubscriptionPayout>());
    }

    private static void ConfigurePayout(EntityTypeBuilder<SubscriptionPayout> builder)
    {
        builder.Property(payout => payout.Id).ValueGeneratedNever();
        // Payout P8: one payout per period, also if two runs of the job overlap.
        builder.HasIndex(payout => new { payout.SubscriptionId, payout.PeriodStartsAt }).IsUnique();
        builder.OwnsMany(payout => payout.Shares, shares =>
        {
            shares.ToTable("PayoutShares");
            shares.WithOwner().HasForeignKey("PayoutId");
            // Each tour has at most one share in a payout.
            shares.HasKey("PayoutId", nameof(PayoutShare.TourId));
        });
        builder.Navigation(payout => payout.Shares).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
