using Payment.Domain.PartnerSales;
using Payment.Domain.ShoppingCarts;

namespace Payment.Tests.Integration.Seeds;

internal static class PartnerSaleSeed
{
    public static readonly PartnerSale MuseumBeforePeriod;
    public static readonly PartnerSale MuseumAtStartOfPeriod;
    public static readonly PartnerSale MuseumAtEndOfPeriod;
    public static readonly PartnerSale CityInPeriod;
    public static readonly PartnerSale CityAfterPeriod;
    public static readonly PartnerSale OtherAuthorsRiverInPeriod;
    public static readonly PartnerSale OtherPartnersRiverInPeriod;

    static PartnerSaleSeed()
    {
        var eligibility = new PartnerSaleEligibility();
        var collection = PartnerCollectionSeed.HistoricalRecommendations;
        var museum = ProductSeed.MuseumWalk;
        var museumCampaign = PartnerCampaignSeed.AnalyticsMuseum;
        var museumReferral = new PartnerReferral(collection.PartnerId, collection.Id, museumCampaign.Id);
        var city = ProductSeed.CityWalk;
        var cityCampaign = PartnerCampaignSeed.AnalyticsCity;
        var cityReferral = new PartnerReferral(collection.PartnerId, collection.Id, cityCampaign.Id);
        var river = ProductSeed.OtherAuthorRiverWalk;
        var riverCampaign = PartnerCampaignSeed.AnalyticsRiver;
        var riverReferral = new PartnerReferral(collection.PartnerId, collection.Id, riverCampaign.Id);

        MuseumBeforePeriod = eligibility.Record(new ReferredTourPurchase(
            TourPurchaseTokenSeed.MuseumBeforeAnalyticsPeriod, museum.Id, museum.AuthorId, museumReferral, 15), collection, museumCampaign)!;
        MuseumAtStartOfPeriod = eligibility.Record(new ReferredTourPurchase(
            TourPurchaseTokenSeed.MuseumAtStartOfAnalyticsPeriod, museum.Id, museum.AuthorId, museumReferral, 15), collection, museumCampaign)!;
        MuseumAtEndOfPeriod = eligibility.Record(new ReferredTourPurchase(
            TourPurchaseTokenSeed.MuseumAtEndOfAnalyticsPeriod, museum.Id, museum.AuthorId, museumReferral, 14), collection, museumCampaign)!;
        CityInPeriod = eligibility.Record(new ReferredTourPurchase(
            TourPurchaseTokenSeed.CityInAnalyticsPeriod, city.Id, city.AuthorId, cityReferral, 20), collection, cityCampaign)!;
        CityAfterPeriod = eligibility.Record(new ReferredTourPurchase(
            TourPurchaseTokenSeed.CityOneDayAfterAnalyticsPeriod, city.Id, city.AuthorId, cityReferral, 25), collection, cityCampaign)!;
        OtherAuthorsRiverInPeriod = eligibility.Record(new ReferredTourPurchase(
            TourPurchaseTokenSeed.OtherAuthorsRiverInAnalyticsPeriod, river.Id, river.AuthorId, riverReferral, 20), collection, riverCampaign)!;
        var otherCollection = PartnerCollectionSeed.OtherPartnersHistoricalRiver;
        var otherReferral = new PartnerReferral(otherCollection.PartnerId, otherCollection.Id, riverCampaign.Id);
        OtherPartnersRiverInPeriod = eligibility.Record(new ReferredTourPurchase(
            TourPurchaseTokenSeed.OtherAuthorsRiverInAnalyticsPeriod, river.Id, river.AuthorId, otherReferral, 20), otherCollection, riverCampaign)!;
    }

    public static PartnerSale[] All =>
        [MuseumBeforePeriod, MuseumAtStartOfPeriod, MuseumAtEndOfPeriod, CityInPeriod, CityAfterPeriod, OtherAuthorsRiverInPeriod];
}
