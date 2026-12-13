using FluentAssertions;
using Payment.Domain.Coupons;
using Payment.Domain.GiftCards;
using Payment.Domain.Products;
using Payment.Domain.ShoppingCarts;
using Shared.Domain.Exceptions;
using Xunit;

namespace Payment.Tests.Unit.ShoppingCarts;

public class BundleCartTests
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void Only_an_unowned_tour_shared_between_items_blocks_adding(bool twoBundles, bool ownsSharedTour)
    {
        var cart = new ShoppingCart(Guid.NewGuid());
        var author = Guid.NewGuid();
        var shared = new Product(Guid.NewGuid(), "Lake walk", author, 20);
        var first = Product.ForBundle(Guid.NewGuid(), "Weekend bundle", author, 30);
        var second = Product.ForBundle(Guid.NewGuid(), "Walking bundle", author, 30);
        var member = new CartTour(shared.TourId, shared.Name, shared.PriceInEc);
        var offers = new Dictionary<Guid, CartBundleOffer>
        {
            [first.BundleId!.Value] = new(true, [member, new(Guid.NewGuid(), "City walk", 20)]),
            [second.BundleId!.Value] = new(true, [member, new(Guid.NewGuid(), "River walk", 20)])
        };
        HashSet<Guid> owned = ownsSharedTour ? [shared.TourId] : [];
        var contents = new CartContents(offers, owned);
        cart.AddItem(twoBundles ? first : shared, contents);

        var add = () => cart.AddItem(second, contents);

        if (ownsSharedTour)
        {
            add.Should().NotThrow();
            cart.Items.Should().HaveCount(2);
        }
        else
        {
            add.Should().Throw<DomainException>().WithMessage("*Lake walk*");
            cart.Items.Should().ContainSingle();
        }
    }

    [Fact]
    public void A_general_coupon_and_gift_card_apply_to_the_personalized_price_in_order()
    {
        var buyer = Guid.NewGuid();
        var author = Guid.NewGuid();
        var now = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(now);
        var owned = new Product(Guid.NewGuid(), "City walk", author, 20);
        var bundle = Product.ForBundle(Guid.NewGuid(), "Weekend bundle", author, 50);
        var offers = new Dictionary<Guid, CartBundleOffer>
        {
            [bundle.BundleId!.Value] = new(true, [new(owned.TourId, owned.Name, 20), new(Guid.NewGuid(), "Lake walk", 40)])
        };
        var contents = new CartContents(offers, new HashSet<Guid> { owned.TourId });
        var cart = new ShoppingCart(buyer);
        cart.AddItem(bundle, contents);
        var coupon = new Coupon(author, new CouponRequest(null, 20, today.AddDays(1)), CouponCode.Generate(), now);
        var card = new GiftCard(Guid.NewGuid(), buyer, 10, null, now.AddDays(-1));
        var pricing = new CartPricing(new CouponAllocation());
        var purchasing = new CartPurchasing(pricing);
        var unused = new HashSet<Guid>();
        purchasing.EnterCoupon(cart, coupon, unused, today, contents);
        purchasing.EnterGiftCard(cart, card, now);

        var price = pricing.Price(cart, [coupon], unused, card, now, contents);

        price.PersonalizedPrices[bundle.Id].Should().Be(30);
        price.DiscountOn(bundle.Id).Should().Be(6);
        price.GiftCardOn(bundle.Id).Should().Be(10);
        price.TotalFromWalletInEc.Should().Be(14);
    }

    [Fact]
    public void A_tour_coupon_does_not_apply_to_a_bundle_containing_that_tour()
    {
        var cart = new ShoppingCart(Guid.NewGuid());
        var author = Guid.NewGuid();
        var tour = new Product(Guid.NewGuid(), "City walk", author, 20);
        var offer = Product.ForBundle(Guid.NewGuid(), "Weekend bundle", author, 30);
        var contents = new CartContents(new Dictionary<Guid, CartBundleOffer>
        {
            [offer.BundleId!.Value] = new(true, [new(tour.TourId, tour.Name, 20), new(Guid.NewGuid(), "Lake walk", 20)])
        }, new HashSet<Guid>());
        cart.AddItem(offer, contents);
        var now = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(now);
        var coupon = new Coupon(author, new CouponRequest(tour.Id, 20, today.AddDays(1)), CouponCode.Generate(), now);
        var purchasing = new CartPurchasing(new CartPricing(new CouponAllocation()));

        var enter = () => purchasing.EnterCoupon(cart, coupon, new HashSet<Guid>(), today, contents);

        enter.Should().Throw<DomainException>();
        cart.CouponIds.Should().BeEmpty();
    }
}
