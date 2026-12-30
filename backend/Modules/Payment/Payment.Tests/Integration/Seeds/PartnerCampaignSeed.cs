using Payment.Domain.PartnerCampaigns;

namespace Payment.Tests.Integration.Seeds;

internal static class PartnerCampaignSeed
{
    public static readonly PartnerCampaign ActiveCity;
    public static readonly PartnerCampaign ScheduledMuseum;
    public static readonly PartnerCampaign EndedMuseum;
    public static readonly PartnerCampaign OtherAuthorsCampaign;

    static PartnerCampaignSeed()
    {
        var now = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(now);
        ActiveCity = new PartnerCampaign(ProductSeed.CityWalk.AuthorId, "City campaign",
            new CampaignPeriod(today.AddDays(-1), today.AddDays(1)), new CommissionRate(10), [ProductSeed.CityWalk.Id], now.AddDays(-1));
        ScheduledMuseum = new PartnerCampaign(ProductSeed.MuseumWalk.AuthorId, "Museum campaign",
            new CampaignPeriod(today.AddDays(3), today.AddDays(4)), new CommissionRate(12), [ProductSeed.MuseumWalk.Id], now.AddDays(-2));
        EndedMuseum = new PartnerCampaign(ProductSeed.MuseumWalk.AuthorId, "Previous museum campaign",
            new CampaignPeriod(today.AddDays(-3), today.AddDays(-2)), new CommissionRate(15), [ProductSeed.MuseumWalk.Id], now.AddDays(-4));
        OtherAuthorsCampaign = new PartnerCampaign(ProductSeed.OtherAuthorRiverWalk.AuthorId, "River campaign",
            new CampaignPeriod(today.AddDays(-1), today.AddDays(1)), new CommissionRate(9), [ProductSeed.OtherAuthorRiverWalk.Id], now.AddDays(-1));
    }

    public static PartnerCampaign[] All => [ActiveCity, ScheduledMuseum, EndedMuseum, OtherAuthorsCampaign];
}
