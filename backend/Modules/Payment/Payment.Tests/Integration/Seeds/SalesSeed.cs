using Payment.Domain.GiftCards;
using Payment.Domain.ShoppingCarts;
using Payment.Domain.TourPurchases;
using Payment.Domain.Wallets;
using Shared.Tests;
using Cart = Payment.Domain.ShoppingCarts.ShoppingCart;

namespace Payment.Tests.Integration.Seeds;

// Not part of PaymentSeed.All: the tests of the sales of a period seed only this wallet and these purchases.
// On one day the buyer gets a deposit of 100 EC, buys a gift card of 10 EC for someone else, and buys
// a bundle of two tours for 30 EC with a 20% coupon and a received gift card of 10 EC.
// Someone else buys a tour at the very end of the day before.
// The authors' earnings are not seeded: these tests read only what the buyers paid.
internal static class SalesSeed
{
    public static readonly DateTime Day = new(2026, 11, 5, 12, 0, 0, DateTimeKind.Utc);

    public static readonly Wallet BuyerWallet;
    public static readonly IReadOnlyCollection<TourPurchaseToken> ToursFromTheBundle;

    public static readonly TourPurchaseToken CityWalkOnTheDayBefore = new(
        WellKnownUsers.EighthExplorer, ProductSeed.CityWalk.TourId, new DateTime(2026, 11, 4, 23, 59, 59, DateTimeKind.Utc));

    static SalesSeed()
    {
        var buyerId = WellKnownUsers.SeventhExplorer;
        BuyerWallet = new Wallet(buyerId);
        BuyerWallet.Deposit(100, WellKnownUsers.Administrator, Day);
        BuyerWallet.PayForGiftCard(10, Day);

        var receivedGiftCard = new GiftCard(WellKnownUsers.SecondExplorer, buyerId, 10, null, Day);
        var cart = new Cart(buyerId);
        cart.AddItem(BundleSeed.CityAndMuseumOffer);
        ToursFromTheBundle = Buy(cart, receivedGiftCard);
    }

    public static object[] All => [BuyerWallet, .. ToursFromTheBundle, CityWalkOnTheDayBefore];

    private static IReadOnlyCollection<TourPurchaseToken> Buy(Cart cart, GiftCard giftCard)
    {
        var pricing = new CartPricing(new CouponAllocation());
        var purchasing = new CartPurchasing(pricing);
        var coupon = CouponSeed.AuthorGeneralCoupon;
        var noIds = new HashSet<Guid>();
        CartTour[] tours =
        [
            new(ProductSeed.CityWalk.TourId, ProductSeed.CityWalk.Name, ProductSeed.CityWalk.PriceInEc),
            new(ProductSeed.MuseumWalk.TourId, ProductSeed.MuseumWalk.Name, ProductSeed.MuseumWalk.PriceInEc)
        ];
        var contents = new CartContents(
            new Dictionary<Guid, CartBundleOffer> { [BundleSeed.PublishedCityAndMuseum.Id] = new(true, tours) }, noIds);

        purchasing.EnterCoupon(cart, coupon, noIds, DateOnly.FromDateTime(Day), contents);
        purchasing.EnterGiftCard(cart, giftCard, Day);
        var price = pricing.Price(cart, [coupon], noIds, giftCard, Day, contents);

        return purchasing.Checkout(cart, BuyerWallet, [coupon], giftCard, new BuyerHistory(noIds, noIds), contents, [],
            tours.Select(tour => tour.TourId).ToHashSet(), price.TotalFromWalletInEc, price.Confirmation(cart, contents), Day).Tokens;
    }
}
