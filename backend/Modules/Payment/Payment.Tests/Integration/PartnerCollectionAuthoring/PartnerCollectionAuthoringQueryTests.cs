using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Payment.Application.PartnerCollectionAuthoring;
using Payment.Domain.PartnerCollections;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Shared.Domain;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.PartnerCollectionAuthoring;

public class PartnerCollectionAuthoringQueryTests : BaseIntegrationTest
{
    private const string CollectionsUrl = "/api/payment/partner-collections";

    public PartnerCollectionAuthoringQueryTests(PaymentApiFactory factory) : base(factory)
    {
        Factory.Reseed<PaymentDbContext>(
            [.. PaymentSeed.All, .. PartnerCampaignSeed.CollectionOffers, .. PartnerCollectionSeed.All]);
        Factory.Reseed<DbContext>(CheckoutTourSeed.All);
    }

    [Fact]
    public async Task A_partner_sees_their_collections_one_page_at_a_time()
    {
        var owner = WellKnownUsers.Explorer;
        using var client = Factory.CreateClientFor(owner, "explorer");
        var own = PartnerCollectionSeed.All.Where(collection => collection.PartnerId == owner)
            .OrderBy(collection => collection.Name).ThenBy(collection => collection.Id).ToList();

        var result = await client.GetFromJsonAsync<PageResult<PartnerCollectionSummaryDto>>(
            $"{CollectionsUrl}?page=2&pageSize=1", JsonOptions);

        result!.TotalCount.Should().Be(own.Count);
        result.Items.Should().ContainSingle().Which.Id.Should().Be(own[1].Id);
    }

    [Fact]
    public async Task A_partner_can_read_their_draft_in_saved_order()
    {
        var draft = PartnerCollectionSeed.DraftWithRecommendations;
        using var client = Factory.CreateClientFor(draft.PartnerId, "explorer");

        var result = await client.GetFromJsonAsync<PartnerCollectionDto>($"{CollectionsUrl}/{draft.Id}", JsonOptions);

        result!.Status.Should().Be(PartnerCollectionStatus.Draft);
        result.PublicCode.Should().BeNull();
        result.Recommendations.Select(recommendation => recommendation.ProductId).Should().Equal(draft.ProductIds);
    }

    [Fact]
    public async Task A_partner_cannot_read_someone_elses_draft()
    {
        var draft = PartnerCollectionSeed.EmptyDraft;
        using var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.GetAsync($"{CollectionsUrl}/{draft.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Active_available_offers_are_sorted_by_estimated_commission_before_pagination()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var expected = new[] { PartnerCampaignSeed.ActiveLake, PartnerCampaignSeed.ActiveCity, PartnerCampaignSeed.OtherAuthorsCampaign };

        var result = await client.GetFromJsonAsync<PageResult<PartnerOfferDto>>(
            $"{CollectionsUrl}/offers?sortByCommission=true&page=2&pageSize=1", JsonOptions);

        result!.TotalCount.Should().Be(expected.Length);
        var offer = result.Items.Should().ContainSingle().Which;
        offer.CampaignId.Should().Be(expected[1].Id);
        offer.EstimatedCommissionInEc.Should().Be(expected[1].CommissionRate.CalculateInEc(ProductSeed.CityWalk.PriceInEc));
    }

    [Theory]
    [InlineData("RiVeR", "River walk")]
    [InlineData("THIRD", "City walk")]
    public async Task Active_offers_can_be_found_by_tour_title_or_author_name(string search, string expectedTour)
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var result = await client.GetFromJsonAsync<PageResult<PartnerOfferDto>>(
            $"{CollectionsUrl}/offers?search={search}", JsonOptions);

        result!.Items.Should().ContainSingle().Which.Name.Should().Be(expectedTour);
    }

    [Fact]
    public async Task The_partners_own_tours_are_absent_from_the_offers()
    {
        using var client = Factory.CreateClientFor(ProductSeed.CityWalk.AuthorId, "explorer");

        var result = await client.GetFromJsonAsync<PageResult<PartnerOfferDto>>($"{CollectionsUrl}/offers", JsonOptions);

        result!.Items.Select(offer => offer.CampaignId)
            .Should().BeEquivalentTo([PartnerCampaignSeed.OtherAuthorsCampaign.Id, PartnerCampaignSeed.ActiveLake.Id]);
    }
}
