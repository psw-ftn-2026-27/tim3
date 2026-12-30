using System.Net.Http.Json;
using Exploration.Domain.Tours;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Payment.Application.PartnerCampaignAuthoring;
using Payment.Domain.PartnerCampaigns;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Shared.Domain;
using Xunit;

namespace Payment.Tests.Integration.PartnerCampaignAuthoring;

public class PartnerCampaignAuthoringQueryTests : BaseIntegrationTest
{
    private const string CampaignsUrl = "/api/payment/partner-campaigns";

    public PartnerCampaignAuthoringQueryTests(PaymentApiFactory factory) : base(factory)
    {
        Factory.Reseed<PaymentDbContext>([.. PaymentSeed.All, .. PartnerCampaignSeed.All, .. BundleSeed.Offers]);
        Factory.Reseed<DbContext>(CheckoutTourSeed.All);
    }

    [Fact]
    public async Task An_author_sees_only_their_campaigns_with_current_status_and_selected_tours()
    {
        var active = PartnerCampaignSeed.ActiveCity;
        using var client = Factory.CreateClientFor(active.AuthorId, "explorer");
        var ownCampaigns = PartnerCampaignSeed.All.Where(campaign => campaign.AuthorId == active.AuthorId).ToList();

        var response = await client.GetFromJsonAsync<PageResult<PartnerCampaignDto>>(CampaignsUrl, JsonOptions);

        response!.TotalCount.Should().Be(ownCampaigns.Count);
        response.Items.Select(campaign => campaign.Id).Should().BeEquivalentTo(ownCampaigns.Select(campaign => campaign.Id));
        response.Items.Select(campaign => campaign.Status).Should().BeEquivalentTo(
            [PartnerCampaignStatus.Scheduled, PartnerCampaignStatus.Active, PartnerCampaignStatus.Ended]);
        var activeCampaign = response.Items.Single(campaign => campaign.Id == active.Id);
        activeCampaign.Should().BeEquivalentTo(new
        {
            active.Name,
            active.Period.StartsOn,
            active.Period.EndsOn,
            CommissionPercent = active.CommissionRate.Percent
        });
        activeCampaign.Products.Select(product => product.Id).Should().Equal(active.ProductIds);
    }

    [Fact]
    public async Task Campaign_pages_are_sliced_without_changing_the_total_count()
    {
        var authorId = PartnerCampaignSeed.ActiveCity.AuthorId;
        using var client = Factory.CreateClientFor(authorId, "explorer");
        var expected = PartnerCampaignSeed.All.Where(campaign => campaign.AuthorId == authorId)
            .OrderByDescending(campaign => campaign.CreatedAt).ThenBy(campaign => campaign.Id).ToList();

        var response = await client.GetFromJsonAsync<PageResult<PartnerCampaignDto>>($"{CampaignsUrl}?page=2&pageSize=1", JsonOptions);

        response!.TotalCount.Should().Be(expected.Count);
        response.Items.Should().ContainSingle().Which.Id.Should().Be(expected[1].Id);
    }

    [Fact]
    public async Task The_tour_picker_returns_only_the_authors_available_paid_individual_tours()
    {
        var authorId = ProductSeed.CityWalk.AuthorId;
        using var client = Factory.CreateClientFor(authorId, "explorer");
        var availableTours = CheckoutTourSeed.All.Where(tour => tour.Status == TourStatus.Published).Select(tour => tour.Id).ToHashSet();
        var expected = ProductSeed.All.Where(product =>
            product.AuthorId == authorId && product.PriceInEc > 0 && availableTours.Contains(product.TourId));

        var response = await client.GetFromJsonAsync<List<PartnerCampaignProductDto>>($"{CampaignsUrl}/available-products", JsonOptions);

        response!.Select(product => product.Id).Should().BeEquivalentTo(expected.Select(product => product.Id));
    }
}
