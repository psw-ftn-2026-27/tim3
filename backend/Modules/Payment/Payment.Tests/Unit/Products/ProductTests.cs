using FluentAssertions;
using Payment.Domain.Products;
using Shared.Domain.Exceptions;
using Xunit;

namespace Payment.Tests.Unit.Products;

public class ProductTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(25)]
    public void A_tour_can_be_offered_for_free_or_at_a_positive_price(int priceInEc)
    {
        var tourId = Guid.NewGuid();
        var authorId = Guid.NewGuid();
        const string name = "City walk";

        var product = new Product(tourId, name, authorId, priceInEc);

        product.TourId.Should().Be(tourId);
        product.Name.Should().Be(name);
        product.AuthorId.Should().Be(authorId);
        product.PriceInEc.Should().Be(priceInEc);
    }

    [Fact]
    public void A_tour_cannot_be_offered_at_a_negative_price()
    {
        var tourId = Guid.NewGuid();
        var authorId = Guid.NewGuid();

        var offerTour = () => new Product(tourId, "City walk", authorId, -1);

        offerTour.Should().Throw<DomainException>();
    }

    [Fact]
    public void The_same_offer_can_be_retried()
    {
        var authorId = Guid.NewGuid();
        var product = new Product(Guid.NewGuid(), "City walk", authorId, 25);

        var retry = () => product.EnsureSameOffer("City walk", authorId, 25);

        retry.Should().NotThrow();
    }

    [Theory]
    [InlineData("City walk", true, 0)]
    [InlineData("City walk", true, 30)]
    [InlineData("City tour", true, 25)]
    [InlineData("City walk", false, 25)]
    public void A_retry_cannot_change_an_existing_offer(string name, bool sameAuthor, int priceInEc)
    {
        var authorId = Guid.NewGuid();
        var retryAuthorId = sameAuthor ? authorId : Guid.NewGuid();
        var product = new Product(Guid.NewGuid(), "City walk", authorId, 25);

        var retry = () => product.EnsureSameOffer(name, retryAuthorId, priceInEc);

        retry.Should().Throw<DomainException>();
        product.Name.Should().Be("City walk");
        product.AuthorId.Should().Be(authorId);
        product.PriceInEc.Should().Be(25);
    }
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void An_offer_requires_a_name(string? name)
    {
        var create = () => new Product(Guid.NewGuid(), name!, Guid.NewGuid(), 25);

        create.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void An_offer_requires_a_tour_and_an_owner(bool missingTour)
    {
        var tourId = missingTour ? Guid.Empty : Guid.NewGuid();
        var authorId = missingTour ? Guid.NewGuid() : Guid.Empty;

        var create = () => new Product(tourId, "City walk", authorId, 25);

        create.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public void Trial_offers_from_one_to_three_free_parts(int freeParts)
    {
        var authorId = Guid.NewGuid();
        var product = new Product(Guid.NewGuid(), "City walk", authorId, 25);

        product.OfferTrial(authorId, freeParts);

        product.TrialOffer.Should().Be(new TrialOffer(freeParts));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void Trial_cannot_offer_fewer_than_one_or_more_than_three_free_parts(int freeParts)
    {
        var authorId = Guid.NewGuid();
        var product = new Product(Guid.NewGuid(), "City walk", authorId, 25);

        var offer = () => product.OfferTrial(authorId, freeParts);

        offer.Should().Throw<DomainException>();
        product.TrialOffer.Should().BeNull();
    }

    [Fact]
    public void Trial_cannot_be_offered_for_a_free_product()
    {
        var authorId = Guid.NewGuid();
        var product = new Product(Guid.NewGuid(), "City walk", authorId, 0);

        var offer = () => product.OfferTrial(authorId, 1);

        offer.Should().Throw<DomainException>();
        product.TrialOffer.Should().BeNull();
    }

    [Fact]
    public void Trial_cannot_be_offered_by_an_author_who_does_not_own_the_product()
    {
        var product = new Product(Guid.NewGuid(), "City walk", Guid.NewGuid(), 25);

        var offer = () => product.OfferTrial(Guid.NewGuid(), 1);

        offer.Should().Throw<DomainException>();
        product.TrialOffer.Should().BeNull();
    }

    [Fact]
    public void New_trial_offer_replaces_the_previous_one()
    {
        var authorId = Guid.NewGuid();
        var product = new Product(Guid.NewGuid(), "City walk", authorId, 25);
        product.OfferTrial(authorId, 1);

        product.OfferTrial(authorId, 3);

        product.TrialOffer.Should().Be(new TrialOffer(3));
    }

    [Fact]
    public void Trial_cannot_be_withdrawn_by_an_author_who_does_not_own_the_product()
    {
        var authorId = Guid.NewGuid();
        var product = new Product(Guid.NewGuid(), "City walk", authorId, 25);
        product.OfferTrial(authorId, 2);

        var withdrawal = () => product.WithdrawTrial(Guid.NewGuid());

        withdrawal.Should().Throw<DomainException>();
        product.TrialOffer.Should().Be(new TrialOffer(2));
    }
}
