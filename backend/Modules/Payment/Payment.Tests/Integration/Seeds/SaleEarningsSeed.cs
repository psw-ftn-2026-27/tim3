using Payment.Domain.ShoppingCarts;
using Payment.Domain.Wallets;
using Shared.Tests;
using Cart = Payment.Domain.ShoppingCarts.ShoppingCart;

namespace Payment.Tests.Integration.Seeds;

// Not part of PaymentSeed.All: seeded on top of it, with the bundles, by the test of the author's earnings.
// A buyer gets City walk for 25 EC and then the bundle of Museum walk and Free walk for 10 EC.
// Both products belong to the same author, who had no wallet before the first sale.
internal static class SaleEarningsSeed
{
    public static readonly DateTime Day = new(2026, 11, 5, 12, 0, 0, DateTimeKind.Utc);
    // Owns nothing in PaymentSeed, so it can buy every tour here.
    public static readonly Guid BuyerId = Guid.Parse("30000000-0000-0000-0000-000000000002");

    public static readonly Wallet BuyerWallet;
    public static readonly Wallet AuthorWallet;
    public static readonly CartPurchase CityWalkPurchase;
    public static readonly CartPurchase BundlePurchase;

    static SaleEarningsSeed()
    {
        var buyerId = BuyerId;
        var pricing = new CartPricing(new CouponAllocation());
        var purchasing = new CartPurchasing(pricing);
        var noIds = new HashSet<Guid>();
        var noHistory = new BuyerHistory(noIds, noIds);
        var museum = ProductSeed.MuseumWalk;
        var free = ProductSeed.FreeWalk;
        CartTour[] bundleTours = [new(museum.TourId, museum.Name, museum.PriceInEc), new(free.TourId, free.Name, free.PriceInEc)];
        var available = new HashSet<Guid> { ProductSeed.CityWalk.TourId, museum.TourId, free.TourId };

        BuyerWallet = new Wallet(buyerId);
        BuyerWallet.Deposit(100, WellKnownUsers.Administrator, Day);
        AuthorWallet = new Wallet(ProductSeed.CityWalk.AuthorId);

        var cityCart = new Cart(buyerId);
        cityCart.AddItem(ProductSeed.CityWalk);
        var cityContents = new CartContents(new Dictionary<Guid, CartBundleOffer>(), noIds);
        var cityPrice = pricing.Price(cityCart, [], noIds, null, Day, cityContents);
        CityWalkPurchase = purchasing.Checkout(
            cityCart, BuyerWallet, [], null, noHistory, cityContents, [], available,
            cityPrice.TotalFromWalletInEc, cityPrice.Confirmation(cityCart, cityContents), Day);
        purchasing.PayEarnings(CityWalkPurchase, [], BuyerWallet, [AuthorWallet]);

        var bundleCart = new Cart(buyerId);
        bundleCart.AddItem(BundleSeed.MuseumAndFreeOffer);
        var bundleContents = new CartContents(
            new Dictionary<Guid, CartBundleOffer> { [BundleSeed.PublishedMuseumAndFree.Id] = new(true, bundleTours) },
            new HashSet<Guid> { ProductSeed.CityWalk.TourId });
        var bundlePrice = pricing.Price(bundleCart, [], noIds, null, Day.AddHours(1), bundleContents);
        BundlePurchase = purchasing.Checkout(
            bundleCart, BuyerWallet, [], null, noHistory, bundleContents, [], available,
            bundlePrice.TotalFromWalletInEc, bundlePrice.Confirmation(bundleCart, bundleContents), Day.AddHours(1));
        purchasing.PayEarnings(BundlePurchase, [], BuyerWallet, [AuthorWallet]);
    }

    public static object[] All =>
    [
        BuyerWallet, AuthorWallet,
        .. CityWalkPurchase.Tokens, .. CityWalkPurchase.Sales,
        .. BundlePurchase.Tokens, .. BundlePurchase.Bundles, .. BundlePurchase.Sales
    ];
}
