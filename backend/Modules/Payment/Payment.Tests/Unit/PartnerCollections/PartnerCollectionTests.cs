using FluentAssertions;
using Payment.Domain.PartnerCampaigns;
using Payment.Domain.PartnerCollections;
using Payment.Domain.Products;
using Shared.Domain.Exceptions;
using Xunit;

namespace Payment.Tests.Unit.PartnerCollections;

public class PartnerCollectionTests
{
    [Fact]
    public void A_tour_cannot_be_recommended_twice()
    {
        var now = DateTime.UtcNow;
        var product = PaidTour();
        var campaign = CampaignFor(product, now);
        var collection = Collection();
        var selection = new PartnerRecommendationSelection();
        selection.AddRecommendation(collection, product, campaign, true, now);

        var addAgain = () => selection.AddRecommendation(collection, product, campaign, true, now);

        addAgain.Should().Throw<DomainException>();
        collection.ProductIds.Should().Equal(product.Id);
    }

    [Theory]
    [InlineData(PartnerRecommendationDirection.Up)]
    [InlineData(PartnerRecommendationDirection.Down)]
    public void Moving_a_recommendation_swaps_it_with_its_neighbour(PartnerRecommendationDirection direction)
    {
        var (collection, first, second) = CollectionWithTwoRecommendations();
        var moving = direction == PartnerRecommendationDirection.Up ? second : first;

        collection.MoveRecommendation(moving, direction);

        collection.ProductIds.Should().Equal(second, first);
    }

    [Fact]
    public void An_empty_draft_cannot_be_published()
    {
        var collection = Collection();

        var publish = collection.Publish;

        publish.Should().Throw<DomainException>();
        collection.Status.Should().Be(PartnerCollectionStatus.Draft);
        collection.PublicCode.Should().BeNull();
    }

    [Fact]
    public void A_published_collection_keeps_its_last_recommendation()
    {
        var (collection, first, second) = CollectionWithTwoRecommendations();
        collection.RemoveRecommendation(second);
        collection.Publish();

        var remove = () => collection.RemoveRecommendation(first);

        remove.Should().Throw<DomainException>();
        collection.ProductIds.Should().Equal(first);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_withdrawn_collection_stays_closed_to_edits_and_publication(bool publishAgain)
    {
        var (collection, _, _) = CollectionWithTwoRecommendations();
        collection.Publish();
        collection.Withdraw();
        var code = collection.PublicCode;

        Action edit = publishAgain ? collection.Publish : () => collection.UpdateDetails("New title", "New description");

        edit.Should().Throw<DomainException>();
        collection.Status.Should().Be(PartnerCollectionStatus.Withdrawn);
        collection.PublicCode.Should().Be(code);
    }

    private static PartnerCollection Collection() =>
        new(Guid.NewGuid(), "Weekend walks", "Two ideas for short walks.");

    private static (PartnerCollection Collection, Guid First, Guid Second) CollectionWithTwoRecommendations()
    {
        var now = DateTime.UtcNow;
        var collection = Collection();
        var first = PaidTour();
        var second = PaidTour();
        var selection = new PartnerRecommendationSelection();
        selection.AddRecommendation(collection, first, CampaignFor(first, now), true, now);
        selection.AddRecommendation(collection, second, CampaignFor(second, now), true, now);
        return (collection, first.Id, second.Id);
    }

    private static Product PaidTour() => new(Guid.NewGuid(), "A short walk", Guid.NewGuid(), 10);

    private static PartnerCampaign CampaignFor(Product product, DateTime now)
    {
        var today = DateOnly.FromDateTime(now);
        return new PartnerCampaign(product.AuthorId, "Walk campaign", new CampaignPeriod(today, today),
            new CommissionRate(15), [product.Id], now);
    }
}
