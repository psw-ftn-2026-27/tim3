using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Payment.Domain.PartnerCampaigns;

namespace Payment.Infrastructure.Persistence.PartnerCampaigns;

internal static class PartnerCampaignConfiguration
{
    public static void ConfigurePartnerCampaigns(this ModelBuilder modelBuilder)
    {
        ConfigurePartnerCampaign(modelBuilder.Entity<PartnerCampaign>());
    }

    private static void ConfigurePartnerCampaign(EntityTypeBuilder<PartnerCampaign> builder)
    {
        builder.Property(campaign => campaign.Id).ValueGeneratedNever();
        builder.HasIndex(campaign => campaign.AuthorId);
        builder.Ignore(campaign => campaign.ProductIds);
        builder.PrimitiveCollection<List<Guid>>("_productIds")
            .HasColumnName("ProductIds")
            .HasDefaultValueSql("'{}'::uuid[]");
        builder.OwnsOne(campaign => campaign.Period);
        builder.OwnsOne(campaign => campaign.CommissionRate);
        builder.Navigation(campaign => campaign.Period).IsRequired();
        builder.Navigation(campaign => campaign.CommissionRate).IsRequired();
    }
}
