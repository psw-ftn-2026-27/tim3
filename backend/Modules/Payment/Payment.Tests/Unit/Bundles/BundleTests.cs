using FluentAssertions;
using Payment.Domain.Bundles;
using Payment.Domain.Products;
using Shared.Domain.Exceptions;
using Xunit;

namespace Payment.Tests.Unit.Bundles;

public class BundleTests
{
    private static readonly Guid AuthorId = Guid.NewGuid();

    [Theory]
    [InlineData(-1)]
    [InlineData(25)]
    [InlineData(26)]
    public void A_new_bundle_price_must_be_non_negative_and_lower_than_the_regular_price(int priceInEc)
    {
        var tour = Tour();

        var create = () => new Bundle(AuthorId, "Bundle", "Description", priceInEc, [tour]);

        create.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(25)]
    [InlineData(26)]
    public void An_invalid_price_cannot_replace_the_saved_bundle_price(int priceInEc)
    {
        var tour = Tour();
        var draft = Draft(tour);

        var update = () => draft.Update("Bundle", "Description", priceInEc, [tour]);

        update.Should().Throw<DomainException>();
        draft.PriceInEc.Should().Be(10);
    }

    [Fact]
    public void A_tour_cannot_appear_twice_in_a_bundle()
    {
        var tour = Tour();

        var create = () => new Bundle(AuthorId, "Bundle", "Description", 10, [tour, tour]);

        create.Should().Throw<DomainException>();
    }

    [Fact]
    public void A_tour_belonging_to_someone_else_cannot_be_added()
    {
        var draft = Draft(Tour());
        var otherAuthorsTour = new Product(Guid.NewGuid(), "Other tour", Guid.NewGuid(), 25);

        var update = () => draft.Update("Bundle", "Description", 10, [otherAuthorsTour]);

        update.Should().Throw<DomainException>();
    }

    [Fact]
    public void A_bundle_offer_is_not_a_tour_and_cannot_be_a_member()
    {
        var offer = Product.ForBundle(Guid.NewGuid(), "Bundle offer", AuthorId, 25);

        var create = () => Draft(offer);

        create.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Publication_requires_at_least_two_different_published_tours(bool includeUnavailableTour)
    {
        var first = Tour();
        var second = Tour();
        Product[] products = includeUnavailableTour ? [first, second] : [first];
        var draft = Draft(products);
        var available = new HashSet<Guid> { first.TourId };

        var publish = () => draft.Publish(products, available);

        publish.Should().Throw<DomainException>();
        draft.Status.Should().Be(BundleStatus.Draft);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Only_drafts_can_be_edited_or_deleted(bool archived)
    {
        Product[] products = [Tour(), Tour()];
        var bundle = Draft(products);
        bundle.Publish(products, products.Select(tour => tour.TourId).ToHashSet());
        if (archived)
        {
            bundle.Archive();
        }

        var update = () => bundle.Update("Updated", "Description", 10, products);
        var delete = bundle.EnsureCanBeDeleted;

        update.Should().Throw<DomainException>();
        delete.Should().Throw<DomainException>();
    }

    [Fact]
    public void A_draft_cannot_be_archived()
    {
        var draft = Draft(Tour());

        var archive = draft.Archive;

        archive.Should().Throw<DomainException>();
    }

    [Fact]
    public void An_archived_bundle_cannot_be_published_again()
    {
        Product[] products = [Tour(), Tour()];
        var available = products.Select(tour => tour.TourId).ToHashSet();
        var bundle = Draft(products);
        bundle.Publish(products, available);
        bundle.Archive();

        var publish = () => bundle.Publish(products, available);

        publish.Should().Throw<DomainException>();
        bundle.Status.Should().Be(BundleStatus.Archived);
    }

    private static Product Tour() => new(Guid.NewGuid(), "Tour", AuthorId, 25);

    private static Bundle Draft(params Product[] products)
    {
        return new Bundle(AuthorId, "Bundle", "Description", 10, products);
    }
}
