using Payment.Domain.GiftCards;
using Payment.Domain.ShoppingCarts;
using Payment.Domain.TourPurchases;
using Payment.Domain.Wallets;
using Shared.Tests;
using Cart = Payment.Domain.ShoppingCarts.ShoppingCart;

namespace Payment.Tests.Integration.Seeds;

// Not part of PaymentSeed.All: the test of the sales of single tours seeds it on top of SalesSeed, where
// both tours are bought in a bundle on the same day. Here another buyer gets City walk on its own, for
// 25 EC with a 20% coupon and a received gift card of 10 EC, and Museum walk on its own a day later.
// The authors' earnings are not seeded: these tests read only what the buyers paid.
internal static class TourSalesSeed
{
    public static readonly Wallet BuyerWallet;
    public static readonly TourPurchaseToken CityWalkOnItsOwn;
    public static readonly TourPurchaseToken MuseumWalkOnTheDayAfter;

    static TourSalesSeed()
    {
        var buyerId = WellKnownUsers.NinthExplorer;
        var pricing = new CartPricing(new CouponAllocation());
        var purchasing = new CartPurchasing(pricing);
        var coupon = CouponSeed.AuthorGeneralCoupon;
        var noIds = new HashSet<Guid>();
        var noHistory = new BuyerHistory(noIds, noIds);
        var contents = new CartContents(new Dictionary<Guid, CartBundleOffer>(), noIds);
        var available = new HashSet<Guid> { ProductSeed.CityWalk.TourId, ProductSeed.MuseumWalk.TourId };
        var day = SalesSeed.Day;
        var dayAfter = day.AddDays(1);

        BuyerWallet = new Wallet(buyerId);
        BuyerWallet.Deposit(100, WellKnownUsers.Administrator, day);

        var giftCard = new GiftCard(WellKnownUsers.SecondExplorer, buyerId, 10, null, day);
        var cityCart = new Cart(buyerId);
        cityCart.AddItem(ProductSeed.CityWalk);
        purchasing.EnterCoupon(cityCart, coupon, noIds, DateOnly.FromDateTime(day), contents);
        purchasing.EnterGiftCard(cityCart, giftCard, day);
        var cityPrice = pricing.Price(cityCart, [coupon], noIds, giftCard, day, contents);
        CityWalkOnItsOwn = purchasing.Checkout(
            cityCart, BuyerWallet, [coupon], giftCard, noHistory, contents, [], available,
            cityPrice.TotalFromWalletInEc, cityPrice.Confirmation(cityCart, contents), day).Tokens.Single();

        var museumCart = new Cart(buyerId);
        museumCart.AddItem(ProductSeed.MuseumWalk);
        var museumPrice = pricing.Price(museumCart, [], noIds, null, dayAfter, contents);
        MuseumWalkOnTheDayAfter = purchasing.Checkout(
            museumCart, BuyerWallet, [], null, noHistory, contents, [], available,
            museumPrice.TotalFromWalletInEc, museumPrice.Confirmation(museumCart, contents), dayAfter).Tokens.Single();
    }

    public static object[] All => [BuyerWallet, CityWalkOnItsOwn, MuseumWalkOnTheDayAfter];
}
