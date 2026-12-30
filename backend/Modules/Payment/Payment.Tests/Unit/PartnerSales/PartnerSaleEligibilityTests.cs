using FluentAssertions;
using Payment.Domain.PartnerCampaigns;
using Payment.Domain.PartnerCollections;
using Payment.Domain.PartnerSales;
using Payment.Domain.Products;
using Payment.Domain.ShoppingCarts;
using Payment.Domain.TourPurchases;
using Payment.Domain.Wallets;
using Xunit;

namespace Payment.Tests.Unit.PartnerSales;

public sealed class PartnerSaleEligibilityTests
{
    private static readonly DateTime StartedAt = new(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);

    private readonly PartnerSaleEligibility _sales = new();

    [Fact]
    public void The_original_campaign_must_still_be_active_when_the_purchase_occurs()
    {
        var (product, campaign, collection, referral) = PublishedOffer();
        var purchase = Purchase(product, referral, Guid.NewGuid(), 100, StartedAt.AddDays(1));

        var sale = _sales.Record(purchase, collection, campaign);

        sale.Should().BeNull();
    }

    [Fact]
    public void A_withdrawn_collection_stops_earning_commission()
    {
        var (product, campaign, collection, referral) = PublishedOffer();
        var purchase = Purchase(product, referral, Guid.NewGuid(), 100, StartedAt);
        collection.Withdraw();

        var sale = _sales.Record(purchase, collection, campaign);

        sale.Should().BeNull();
    }

    [Fact]
    public void Buying_through_ones_own_collection_earns_no_commission()
    {
        var (product, campaign, collection, referral) = PublishedOffer();
        var purchase = Purchase(product, referral, collection.PartnerId, 100, StartedAt);

        var sale = _sales.Record(purchase, collection, campaign);

        sale.Should().BeNull();
    }

    [Fact]
    public void Buying_ones_own_tour_does_not_pay_the_other_partners_commission()
    {
        var (product, campaign, collection, referral) = PublishedOffer();
        var purchase = Purchase(product, referral, product.AuthorId, 100, StartedAt);

        var sale = _sales.Record(purchase, collection, campaign);

        sale.Should().BeNull();
    }

    [Fact]
    public void A_purchase_with_a_final_price_of_zero_is_not_a_partner_sale()
    {
        var (product, campaign, collection, referral) = PublishedOffer();
        var purchase = Purchase(product, referral, Guid.NewGuid(), 0, StartedAt);

        var sale = _sales.Record(purchase, collection, campaign);

        sale.Should().BeNull();
    }

    [Fact]
    public void A_small_paid_purchase_still_counts_after_its_recommendation_is_removed()
    {
        var (product, campaign, collection, referral) = PublishedOffer();
        var purchase = Purchase(product, referral, Guid.NewGuid(), 1, StartedAt);
        collection.RemoveRecommendation(product.Id);

        var sale = _sales.Record(purchase, collection, campaign);

        sale.Should().NotBeNull();
        sale!.FinalPriceInEc.Should().Be(1);
        sale.CommissionInEc.Should().Be(0);
    }

    [Fact]
    public void A_commission_rounded_down_to_zero_does_not_create_a_wallet_transaction()
    {
        var (product, campaign, collection, referral) = PublishedOffer();
        var sale = _sales.Record(Purchase(product, referral, Guid.NewGuid(), 1, StartedAt), collection, campaign)!;
        var wallet = new Wallet(collection.PartnerId);

        wallet.CreditPartnerCommission(sale);

        wallet.Balance.Should().Be(0);
        wallet.Transactions.Should().BeEmpty();
    }

    private static (Product, PartnerCampaign, PartnerCollection, PartnerReferral) PublishedOffer()
    {
        var authorId = Guid.NewGuid();
        var product = new Product(Guid.NewGuid(), "River walk", authorId, 100);
        var secondProduct = new Product(Guid.NewGuid(), "Museum walk", authorId, 100);
        var today = DateOnly.FromDateTime(StartedAt);
        var campaign = new PartnerCampaign(authorId, "Campaign", new CampaignPeriod(today, today),
            new CommissionRate(15), [product.Id, secondProduct.Id], StartedAt);
        var collection = new PartnerCollection(Guid.NewGuid(), "Weekend walks", "Two suggested walks.");
        var selection = new PartnerRecommendationSelection();
        selection.AddRecommendation(collection, product, campaign, true, StartedAt);
        selection.AddRecommendation(collection, secondProduct, campaign, true, StartedAt);
        collection.Publish();
        return (product, campaign, collection, new PartnerReferral(collection.PartnerId, collection.Id, campaign.Id));
    }

    private static ReferredTourPurchase Purchase(
        Product product, PartnerReferral referral, Guid buyerId, int price, DateTime purchasedAt) =>
        new(new TourPurchaseToken(buyerId, product.TourId, purchasedAt), product.Id, product.AuthorId, referral, price);
}
