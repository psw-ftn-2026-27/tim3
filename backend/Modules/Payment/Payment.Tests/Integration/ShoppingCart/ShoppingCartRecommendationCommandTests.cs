using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Payment.Application.ShoppingCart;
using Payment.Domain.ShoppingCarts;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.ShoppingCart;

public sealed class ShoppingCartRecommendationCommandTests : BaseIntegrationTest
{
    private const string RecommendedItemsUrl = "/api/payment/cart/items/recommended";

    public ShoppingCartRecommendationCommandTests(PaymentApiFactory factory) : base(factory)
    {
        Factory.Reseed<PaymentDbContext>(
            [ProductSeed.SummitWalk, PartnerCollectionSeed.PublishedSummit, PartnerCampaignSeed.ActiveSummit]);
        Factory.Reseed<DbContext>([CheckoutTourSeed.SummitWalk]);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_published_tour_can_be_added_with_the_current_offer_or_without_one_when_it_has_ended(bool active)
    {
        var buyerId = WellKnownUsers.SeventhExplorer;
        var collection = PartnerCollectionSeed.PublishedSummit;
        var campaign = active ? PartnerCampaignSeed.ActiveSummit : PartnerCampaignSeed.ExpiredSummit;
        Factory.Reseed<PaymentDbContext>([ProductSeed.SummitWalk, collection, campaign]);
        using var client = Factory.CreateClientFor(buyerId, "explorer");

        var response = await client.PostAsJsonAsync(RecommendedItemsUrl, SummitRecommendation());

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var db = Factory.CreateContext<PaymentDbContext>();
        var cart = await db.ShoppingCarts.SingleAsync(row => row.UserId == buyerId);
        var item = cart.Items.Should().ContainSingle().Which;
        item.ProductId.Should().Be(ProductSeed.SummitWalk.Id);
        var expectedReferral = active ? new PartnerReferral(collection.PartnerId, collection.Id, campaign.Id) : null;
        item.PartnerReferral.Should().Be(expectedReferral);
    }

    [Fact]
    public async Task A_tour_that_became_unavailable_cannot_be_added_from_a_previous_recommendation()
    {
        var buyerId = WellKnownUsers.SeventhExplorer;
        Factory.Reseed<DbContext>([]);
        using var client = Factory.CreateClientFor(buyerId, "explorer");

        var response = await client.PostAsJsonAsync(RecommendedItemsUrl, SummitRecommendation());

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var db = Factory.CreateContext<PaymentDbContext>();
        (await db.ShoppingCarts.AnyAsync(row => row.UserId == buyerId)).Should().BeFalse();
    }

    [Fact]
    public async Task A_recommendation_cannot_be_added_from_a_collection_the_buyer_cannot_open()
    {
        var buyerId = WellKnownUsers.SeventhExplorer;
        var collection = PartnerCollectionSeed.Withdrawn;
        Factory.Reseed<PaymentDbContext>([ProductSeed.CityWalk, collection, PartnerCampaignSeed.ActiveCity]);
        using var client = Factory.CreateClientFor(buyerId, "explorer");

        var response = await client.PostAsJsonAsync(RecommendedItemsUrl,
            new AddRecommendedTourDto(collection.PublicCode!.Value, ProductSeed.CityWalk.Id));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var db = Factory.CreateContext<PaymentDbContext>();
        (await db.ShoppingCarts.AnyAsync(row => row.UserId == buyerId)).Should().BeFalse();
    }

    [Theory]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    [InlineData("administrator", HttpStatusCode.Forbidden)]
    public async Task Only_authenticated_explorers_can_add_recommendations_to_their_cart(string? role, HttpStatusCode expected)
    {
        using var client = role is null ? Factory.CreateClient() : Factory.CreateClientFor(WellKnownUsers.Administrator, role);

        var response = await client.PostAsJsonAsync(RecommendedItemsUrl, SummitRecommendation());

        response.StatusCode.Should().Be(expected);
    }

    private static AddRecommendedTourDto SummitRecommendation() =>
        new(PartnerCollectionSeed.PublishedSummit.PublicCode!.Value, ProductSeed.SummitWalk.Id);
}
