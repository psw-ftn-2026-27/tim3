using Payment.Domain.PartnerCampaigns;

namespace Payment.Tests.Integration.Seeds;

internal static class PartnerCampaignSeed
{
    public static readonly PartnerCampaign ActiveCity;
    public static readonly PartnerCampaign ScheduledMuseum;
    public static readonly PartnerCampaign EndedMuseum;
    public static readonly PartnerCampaign OtherAuthorsCampaign;
    public static readonly PartnerCampaign ActiveLake;
    public static readonly PartnerCampaign ArchivedOffer;
    public static readonly PartnerCampaign ReplacedCity;
    public static readonly PartnerCampaign ReplacementCity;
    public static readonly PartnerCampaign ActiveSummit;
    public static readonly PartnerCampaign ExpiredSummit;
    public static readonly PartnerCampaign ReplacementSummit;
    public static readonly PartnerCampaign AnalyticsMuseum;
    public static readonly PartnerCampaign AnalyticsCity;
    public static readonly PartnerCampaign AnalyticsRiver;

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
        ActiveLake = new PartnerCampaign(ProductSeed.OtherAuthorLakeWalkWithUntriedTrial.AuthorId, "Lake campaign",
            new CampaignPeriod(today, today.AddDays(1)), new CommissionRate(30), [ProductSeed.OtherAuthorLakeWalkWithUntriedTrial.Id], now);
        ArchivedOffer = new PartnerCampaign(ProductSeed.ArchivedWalk.AuthorId, "Archived tour campaign",
            new CampaignPeriod(today, today.AddDays(1)), new CommissionRate(30), [ProductSeed.ArchivedWalk.Id], now);
        ReplacedCity = new PartnerCampaign(ProductSeed.CityWalk.AuthorId, "Replaced city campaign",
            new CampaignPeriod(today.AddDays(-1), today.AddDays(1)), new CommissionRate(10), [ProductSeed.CityWalk.Id], now.AddDays(-1));
        ReplacedCity.EndEarly(now);
        ReplacementCity = new PartnerCampaign(ProductSeed.CityWalk.AuthorId, "Replacement city campaign",
            new CampaignPeriod(today, today.AddDays(1)), new CommissionRate(20), [ProductSeed.CityWalk.Id], now);
        ActiveSummit = new PartnerCampaign(ProductSeed.SummitWalk.AuthorId, "Summit campaign",
            new CampaignPeriod(today.AddDays(-1), today.AddDays(1)), new CommissionRate(15), [ProductSeed.SummitWalk.Id], now.AddDays(-1));
        ExpiredSummit = new PartnerCampaign(ProductSeed.SummitWalk.AuthorId, "Previous summit campaign",
            new CampaignPeriod(today.AddDays(-3), today.AddDays(-1)), new CommissionRate(15), [ProductSeed.SummitWalk.Id], now.AddDays(-3));
        ReplacementSummit = new PartnerCampaign(ProductSeed.SummitWalk.AuthorId, "Replacement summit campaign",
            new CampaignPeriod(today, today.AddDays(1)), new CommissionRate(20), [ProductSeed.SummitWalk.Id], now);

        var historicalStart = new DateOnly(2026, 8, 31);
        var historicalEnd = new DateOnly(2026, 9, 4);
        var historicalCreatedAt = historicalStart.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        AnalyticsMuseum = new PartnerCampaign(ProductSeed.MuseumWalk.AuthorId, "Historical museum campaign",
            new CampaignPeriod(historicalStart, historicalEnd), new CommissionRate(30), [ProductSeed.MuseumWalk.Id], historicalCreatedAt);
        AnalyticsCity = new PartnerCampaign(ProductSeed.CityWalk.AuthorId, "Historical city campaign",
            new CampaignPeriod(historicalStart, historicalEnd), new CommissionRate(20), [ProductSeed.CityWalk.Id], historicalCreatedAt);
        AnalyticsRiver = new PartnerCampaign(ProductSeed.OtherAuthorRiverWalk.AuthorId, "Historical river campaign",
            new CampaignPeriod(historicalStart, historicalEnd), new CommissionRate(15), [ProductSeed.OtherAuthorRiverWalk.Id], historicalCreatedAt);
    }

    public static PartnerCampaign[] All => [ActiveCity, ScheduledMuseum, EndedMuseum, OtherAuthorsCampaign];
    public static PartnerCampaign[] CollectionOffers => [.. All, ActiveLake, ArchivedOffer];
    public static PartnerCampaign[] ReplacementOffers =>
        [ReplacedCity, ReplacementCity, ScheduledMuseum, EndedMuseum, OtherAuthorsCampaign, ActiveLake, ArchivedOffer];
    public static PartnerCampaign[] ForPartnerSalesAnalytics => [AnalyticsMuseum, AnalyticsCity, AnalyticsRiver];
}
