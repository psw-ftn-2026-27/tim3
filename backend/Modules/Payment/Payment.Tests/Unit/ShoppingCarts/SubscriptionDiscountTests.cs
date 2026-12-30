using FluentAssertions;
using Payment.Domain.Coupons;
using Payment.Domain.GiftCards;
using Payment.Domain.Products;
using Payment.Domain.ShoppingCarts;
using Payment.Domain.Wallets;
using Xunit;

namespace Payment.Tests.Unit.ShoppingCarts;

public sealed class SubscriptionDiscountTests
{
    private const int Rare = 30;
    private static readonly DateTime Now = new(2027, 1, 10, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Rare_on_a_bundle_is_taken_from_the_price_after_the_owned_tours_and_rounded_down()
    {
        var owned = new Product(Guid.NewGuid(), "City walk", Guid.NewGuid(), 20);
        var bundle = Product.ForBundle(Guid.NewGuid(), "Weekend bundle", owned.AuthorId, 55);
        var contents = new CartContents(
            new Dictionary<Guid, CartBundleOffer>
            {
                [bundle.BundleId!.Value] = new(true, [new(owned.TourId, owned.Name, 20), new(Guid.NewGuid(), "Lake walk", 40)])
            },
            new HashSet<Guid> { owned.TourId });
        var cart = new ShoppingCart(Guid.NewGuid());
        cart.AddItem(bundle, contents);

        var price = Pricing().Price(cart, [], new HashSet<Guid>(), null, Now, contents, Rare);

        price.SubscriptionDiscountOn(bundle.Id).Should().Be(10);
        price.TotalFromWalletInEc.Should().Be(25);
    }

    [Theory]
    [InlineData(20, false)]
    [InlineData(30, false)]
    [InlineData(50, true)]
    public void A_coupon_smaller_than_or_equal_to_rare_loses_and_stays_unused_and_a_larger_one_wins(
        int couponPercent, bool couponWins)
    {
        var product = new Product(Guid.NewGuid(), "City walk", Guid.NewGuid(), 100);
        var cart = new ShoppingCart(Guid.NewGuid());
        cart.AddItem(product);
        var coupon = CouponOf(product.AuthorId, couponPercent);
        new CartPurchasing(Pricing()).EnterCoupon(cart, coupon, new HashSet<Guid>(), DateOnly.FromDateTime(Now));

        var price = Pricing().Price(cart, [coupon], new HashSet<Guid>(), null, Now, null, Rare);

        price.DiscountOn(product.Id).Should().Be(couponWins ? couponPercent : 0);
        price.SubscriptionDiscountOn(product.Id).Should().Be(couponWins ? 0 : Rare);
        price.Coupons.Coupons.Single().Reason.Should().Be(couponWins ? null : CouponNotAppliedReason.BetterSubscriptionDiscount);
    }

    // Guards that the gift card covers only what Rare left: 70 EC of the first tour and 30 EC of the second.
    [Fact]
    public void A_gift_card_with_rare_covers_each_tour_only_up_to_its_discounted_price()
    {
        var first = new Product(Guid.NewGuid(), "City walk", Guid.NewGuid(), 100);
        var second = new Product(Guid.NewGuid(), "Museum walk", first.AuthorId, 100);
        var cart = new ShoppingCart(Guid.NewGuid());
        cart.AddItem(first);
        cart.AddItem(second);
        var giftCard = new GiftCard(Guid.NewGuid(), cart.UserId, 100, null, Now.AddDays(-1));
        new CartPurchasing(Pricing()).EnterGiftCard(cart, giftCard, Now);

        var price = Pricing().Price(cart, [], new HashSet<Guid>(), giftCard, Now, null, Rare);

        (price.GiftCardOn(first.Id), price.GiftCardOn(second.Id)).Should().Be((70, 30));
        price.TotalFromWalletInEc.Should().Be(40);
    }

    [Fact]
    public void A_purchase_with_rare_shares_the_discounted_price_with_the_author_and_does_not_spend_a_weaker_coupon()
    {
        var authorId = Guid.NewGuid();
        var tour = new Product(Guid.NewGuid(), "City walk", authorId, 100);
        var bundleTour = new Product(Guid.NewGuid(), "Lake walk", authorId, 50);
        var bundle = Product.ForBundle(Guid.NewGuid(), "Lake bundle", authorId, 40);
        var contents = new CartContents(
            new Dictionary<Guid, CartBundleOffer>
            {
                [bundle.BundleId!.Value] = new(true, [new(bundleTour.TourId, bundleTour.Name, 50)])
            },
            new HashSet<Guid>());
        var cart = new ShoppingCart(Guid.NewGuid());
        cart.AddItem(tour, contents);
        cart.AddItem(bundle, contents);
        var coupon = CouponOf(authorId, 20);
        var noIds = new HashSet<Guid>();
        new CartPurchasing(Pricing()).EnterCoupon(cart, coupon, noIds, DateOnly.FromDateTime(Now), contents);
        var buyerWallet = new Wallet(cart.UserId);
        buyerWallet.Deposit(98, Guid.NewGuid(), Now.AddHours(-1));
        var quote = Pricing().Price(cart, [coupon], noIds, null, Now, contents, Rare).Confirmation(cart, contents);

        var purchase = new CartPurchasing(Pricing()).Checkout(
            cart, buyerWallet, [coupon], null, new BuyerHistory(noIds, noIds), contents, [],
            new HashSet<Guid> { tour.TourId, bundleTour.TourId }, 98, quote, Now, Rare);

        purchase.Sales.Single(sale => sale.ProductId == tour.Id).Split.AuthorShareInEc.Should().Be(59);
        purchase.Tokens.Should().OnlyContain(token => token.CouponId == null);
        purchase.Bundles.Single().PriceInEc.Should().Be(28);
        buyerWallet.Balance.Should().Be(0);
    }

    private static CartPricing Pricing() => new(new CouponAllocation());

    private static Coupon CouponOf(Guid authorId, int percent)
    {
        return new Coupon(
            authorId, new CouponRequest(null, percent, DateOnly.FromDateTime(Now).AddDays(10)), CouponCode.Generate(), Now);
    }
}
