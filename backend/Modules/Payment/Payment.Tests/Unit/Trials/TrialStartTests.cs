using FluentAssertions;
using Payment.Domain.Products;
using Payment.Domain.Trials;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Unit.Trials;

public class TrialStartTests
{
    private static readonly Guid AuthorId = WellKnownUsers.Explorer;
    private static readonly Guid BuyerId = WellKnownUsers.SecondExplorer;
    private static readonly DateTime Now = new(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);

    private static Product CreateProductWithTrial(int freeParts)
    {
        var product = new Product(Guid.NewGuid(), "City walk", AuthorId, 25);
        product.OfferTrial(AuthorId, freeParts);
        return product;
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void Author_of_the_tour_and_buyer_who_owns_it_cannot_start_a_trial(bool isAuthor, bool ownsTour)
    {
        var product = CreateProductWithTrial(2);
        var buyerId = isAuthor ? AuthorId : BuyerId;

        var start = () => new TrialStart().Start(buyerId, product, true, ownsTour, null, Now);

        start.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(1)]
    [InlineData(30)]
    public void Buyer_who_already_tried_the_tour_cannot_start_another_trial_whether_it_is_active_or_expired(int daysAgo)
    {
        var product = CreateProductWithTrial(2);
        var existingTrial = new Trial(BuyerId, product.TourId, 2, Now.AddDays(-daysAgo));

        var start = () => new TrialStart().Start(BuyerId, product, true, false, existingTrial, Now);

        start.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void Trial_cannot_start_for_a_product_without_a_trial_offer_or_a_tour_that_is_not_published(
        bool offersTrial, bool tourAvailable)
    {
        var product = offersTrial ? CreateProductWithTrial(2) : new Product(Guid.NewGuid(), "City walk", AuthorId, 25);

        var start = () => new TrialStart().Start(BuyerId, product, tourAvailable, false, null, Now);

        start.Should().Throw<DomainException>();
    }

    [Fact]
    public void Started_trial_remembers_the_buyer_the_tour_and_the_free_parts_of_the_offer()
    {
        var product = CreateProductWithTrial(3);

        var trial = new TrialStart().Start(BuyerId, product, true, false, null, Now);

        trial.BuyerId.Should().Be(BuyerId);
        trial.TourId.Should().Be(product.TourId);
        trial.FreeParts.Should().Be(3);
        trial.StartedAt.Should().Be(Now);
    }
}
