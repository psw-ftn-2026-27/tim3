using FluentAssertions;
using Payment.Domain.PartnerCampaigns;
using Payment.Domain.Products;
using Shared.Domain.Exceptions;
using Xunit;

namespace Payment.Tests.Unit.PartnerCampaigns;

public class PartnerCampaignCreationTests
{
    private static readonly DateTime Now = new(2026, 12, 28, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Today = DateOnly.FromDateTime(Now);

    [Theory]
    [InlineData("other author")]
    [InlineData("free")]
    [InlineData("bundle")]
    [InlineData("unavailable")]
    public void An_ineligible_product_cannot_be_included_in_a_campaign(string kind)
    {
        var authorId = Guid.NewGuid();
        var product = kind switch
        {
            "other author" => new Product(Guid.NewGuid(), "Other tour", Guid.NewGuid(), 15),
            "free" => new Product(Guid.NewGuid(), "Free tour", authorId, 0),
            "bundle" => Product.ForBundle(Guid.NewGuid(), "Bundle", authorId, 15),
            _ => PaidTour(authorId)
        };
        HashSet<Guid> availableTourIds = kind == "unavailable" ? [] : [product.TourId];
        var creation = new PartnerCampaignCreation();

        var create = () => creation.Create(authorId, "Winter tours", new CampaignPeriod(Today, Today),
            new CommissionRate(10), [product.Id], [product], availableTourIds, [], Now);

        create.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void A_tour_cannot_join_a_campaign_overlapping_an_active_or_scheduled_campaign(int startsInDays)
    {
        var product = PaidTour(Guid.NewGuid());
        var sharedDay = Today.AddDays(2);
        var existing = new PartnerCampaign(product.AuthorId, "First campaign",
            new CampaignPeriod(Today.AddDays(startsInDays), sharedDay), new CommissionRate(10), [product.Id], Now.AddDays(-1));

        var create = () => CreateCampaign(product, new CampaignPeriod(sharedDay, sharedDay.AddDays(1)), existing);

        create.Should().Throw<DomainException>();
    }

    [Fact]
    public void A_tour_can_join_a_new_campaign_immediately_after_its_previous_campaign_ends()
    {
        var product = PaidTour(Guid.NewGuid());
        var existing = new PartnerCampaign(product.AuthorId, "First campaign",
            new CampaignPeriod(Today.AddDays(-1), Today.AddDays(2)), new CommissionRate(10), [product.Id], Now.AddDays(-1));
        existing.EndEarly(Now);

        var replacement = CreateCampaign(product, new CampaignPeriod(Today, Today.AddDays(2)), existing);

        replacement.StatusAt(Now).Should().Be(PartnerCampaignStatus.Active);
        replacement.ProductIds.Should().ContainSingle().Which.Should().Be(product.Id);
    }

    private static Product PaidTour(Guid authorId) => new(Guid.NewGuid(), "Paid tour", authorId, 15);

    private static PartnerCampaign CreateCampaign(Product product, CampaignPeriod period, PartnerCampaign existing)
    {
        return new PartnerCampaignCreation().Create(product.AuthorId, "Replacement campaign", period,
            new CommissionRate(10), [product.Id], [product], new HashSet<Guid> { product.TourId }, [existing], Now);
    }
}
