using Payment.Domain.PartnerCollections;
using Payment.Domain.PartnerSales;
using Payment.Domain.ShoppingCarts;
using Shared.Tests;

namespace Payment.Tests.Integration.Seeds;

internal static class PartnerCollectionSeed
{
    public static readonly PartnerCollection EmptyDraft;
    public static readonly PartnerCollection DraftWithRecommendations;
    public static readonly PartnerCollection DraftWithRiverRecommendation;
    public static readonly PartnerCollection DraftByTourAuthor;
    public static readonly PartnerCollection Published;
    public static readonly PartnerCollection UpdatedPublication;
    public static readonly PartnerCollection Withdrawn;
    public static readonly PartnerCollection PublishedSummit;
    public static readonly PartnerCollection HistoricalRecommendations;
    public static readonly (PartnerCollection Collection, PartnerSale PriorSale) WithdrawnHistoricCity;
    public static readonly PartnerCollection OtherPartnersHistoricalRiver;

    static PartnerCollectionSeed()
    {
        var now = DateTime.UtcNow;
        var selection = new PartnerRecommendationSelection();

        EmptyDraft = new PartnerCollection(WellKnownUsers.Explorer, "Weekend walks", "Ideas for a short weekend.");

        DraftWithRecommendations = new PartnerCollection(WellKnownUsers.Explorer, "Waterside draft", "Two walks.");
        selection.AddRecommendation(DraftWithRecommendations, ProductSeed.CityWalk, PartnerCampaignSeed.ActiveCity, true, now);
        selection.AddRecommendation(DraftWithRecommendations, ProductSeed.OtherAuthorRiverWalk, PartnerCampaignSeed.OtherAuthorsCampaign, true, now);

        DraftWithRiverRecommendation = new PartnerCollection(WellKnownUsers.Explorer, "River draft", "A walk by the river.");
        selection.AddRecommendation(DraftWithRiverRecommendation, ProductSeed.OtherAuthorRiverWalk, PartnerCampaignSeed.OtherAuthorsCampaign, true, now);

        DraftByTourAuthor = new PartnerCollection(ProductSeed.CityWalk.AuthorId, "City author's draft", "A partner's own draft.");

        Published = new PartnerCollection(WellKnownUsers.Explorer, "City and river", "Two published recommendations.");
        selection.AddRecommendation(Published, ProductSeed.CityWalk, PartnerCampaignSeed.ActiveCity, true, now);
        selection.AddRecommendation(Published, ProductSeed.OtherAuthorRiverWalk, PartnerCampaignSeed.OtherAuthorsCampaign, true, now);
        Published.Publish();

        UpdatedPublication = new PartnerCollection(WellKnownUsers.Explorer, "Walks", "Two recommendations.");
        selection.AddRecommendation(UpdatedPublication, ProductSeed.CityWalk, PartnerCampaignSeed.ActiveCity, true, now);
        selection.AddRecommendation(UpdatedPublication, ProductSeed.OtherAuthorRiverWalk, PartnerCampaignSeed.OtherAuthorsCampaign, true, now);
        UpdatedPublication.Publish();
        UpdatedPublication.MoveRecommendation(ProductSeed.OtherAuthorRiverWalk.Id, PartnerRecommendationDirection.Up);
        UpdatedPublication.UpdateDetails("Evening walks", "Start at the river.");

        Withdrawn = new PartnerCollection(WellKnownUsers.Explorer, "Former recommendations", "An older collection.");
        selection.AddRecommendation(Withdrawn, ProductSeed.CityWalk, PartnerCampaignSeed.ActiveCity, true, now);
        Withdrawn.Publish();
        Withdrawn.Withdraw();

        PublishedSummit = new PartnerCollection(WellKnownUsers.Explorer, "Summit walks", "A walk to the summit.");
        selection.AddRecommendation(PublishedSummit, ProductSeed.SummitWalk, PartnerCampaignSeed.ActiveSummit, true, now);
        PublishedSummit.Publish();

        var historicalDate = PartnerCampaignSeed.AnalyticsMuseum.CreatedAt;
        HistoricalRecommendations = new PartnerCollection(WellKnownUsers.Explorer, "Historic walks", "Museum, city and river walks.");
        selection.AddRecommendation(HistoricalRecommendations, ProductSeed.MuseumWalk, PartnerCampaignSeed.AnalyticsMuseum, true, historicalDate);
        selection.AddRecommendation(HistoricalRecommendations, ProductSeed.CityWalk, PartnerCampaignSeed.AnalyticsCity, true, historicalDate);
        selection.AddRecommendation(HistoricalRecommendations, ProductSeed.OtherAuthorRiverWalk, PartnerCampaignSeed.AnalyticsRiver, true, historicalDate);
        HistoricalRecommendations.Publish();

        var city = ProductSeed.CityWalk;
        var cityCampaign = PartnerCampaignSeed.AnalyticsCity;
        var formerCity = new PartnerCollection(WellKnownUsers.Explorer, "Former historic city walks", "An older city collection.");
        selection.AddRecommendation(formerCity, city, cityCampaign, true, historicalDate);
        formerCity.Publish();
        var referral = new PartnerReferral(formerCity.PartnerId, formerCity.Id, cityCampaign.Id);
        var purchase = new ReferredTourPurchase(
            TourPurchaseTokenSeed.CityInAnalyticsPeriod, city.Id, city.AuthorId, referral, 20);
        var sale = new PartnerSaleEligibility().Record(purchase, formerCity, cityCampaign)!;
        formerCity.Withdraw();
        WithdrawnHistoricCity = (formerCity, sale);

        OtherPartnersHistoricalRiver = new PartnerCollection(WellKnownUsers.SecondExplorer, "River history", "Walks by another partner.");
        selection.AddRecommendation(OtherPartnersHistoricalRiver, ProductSeed.OtherAuthorRiverWalk,
            PartnerCampaignSeed.AnalyticsRiver, true, historicalDate);
        OtherPartnersHistoricalRiver.Publish();
    }

    public static PartnerCollection[] All =>
        [EmptyDraft, DraftWithRecommendations, DraftWithRiverRecommendation, DraftByTourAuthor, Published, UpdatedPublication, Withdrawn];
}
