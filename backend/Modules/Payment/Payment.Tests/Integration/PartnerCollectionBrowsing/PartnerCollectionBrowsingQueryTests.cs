using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Payment.Application.PartnerCollectionBrowsing;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Xunit;

namespace Payment.Tests.Integration.PartnerCollectionBrowsing;

public class PartnerCollectionBrowsingQueryTests : BaseIntegrationTest
{
    private const string PublishedCollectionsUrl = "/api/payment/collections";

    public PartnerCollectionBrowsingQueryTests(PaymentApiFactory factory) : base(factory)
    {
        Factory.Reseed<PaymentDbContext>([.. PaymentSeed.All, .. PartnerCollectionSeed.All]);
        Factory.Reseed<DbContext>(CheckoutTourSeed.All);
    }

    [Fact]
    public async Task A_guest_sees_only_tours_that_are_still_available_for_purchase()
    {
        var collection = PartnerCollectionSeed.Published;
        var unavailable = ProductSeed.CityWalk;
        Factory.Reseed<DbContext>(CheckoutTourSeed.All.Where(tour => tour.Id != unavailable.TourId));
        using var guest = Factory.CreateClient();

        var result = await guest.GetFromJsonAsync<PublishedPartnerCollectionDto>(
            $"{PublishedCollectionsUrl}/{collection.PublicCode}", JsonOptions);

        result!.Recommendations.Select(recommendation => recommendation.ProductId)
            .Should().Equal(collection.ProductIds.Where(productId => productId != unavailable.Id));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_guest_sees_the_latest_details_and_order_of_a_published_collection(bool updatedPublication)
    {
        var collection = updatedPublication ? PartnerCollectionSeed.UpdatedPublication : PartnerCollectionSeed.Published;
        using var guest = Factory.CreateClient();

        var result = await guest.GetFromJsonAsync<PublishedPartnerCollectionDto>(
            $"{PublishedCollectionsUrl}/{collection.PublicCode}", JsonOptions);

        result!.Name.Should().Be(collection.Name);
        result.Description.Should().Be(collection.Description);
        result.Recommendations.Select(recommendation => recommendation.ProductId).Should().Equal(collection.ProductIds);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_guest_cannot_open_a_draft_or_a_withdrawn_collection(bool withdrawn)
    {
        var unavailable = withdrawn ? PartnerCollectionSeed.Withdrawn.PublicCode : PartnerCollectionSeed.EmptyDraft.Id;
        using var guest = Factory.CreateClient();

        var response = await guest.GetAsync($"{PublishedCollectionsUrl}/{unavailable}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
