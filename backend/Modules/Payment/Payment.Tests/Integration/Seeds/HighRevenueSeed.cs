using Payment.Domain.Products;
using Payment.Domain.ShoppingCarts;
using Payment.Domain.Wallets;
using Shared.Tests;
using Cart = Payment.Domain.ShoppingCarts.ShoppingCart;

namespace Payment.Tests.Integration.Seeds;

// Not part of PaymentSeed.All: only the test of a very high revenue seeds it. Two buyers get the same
// tour for 1,100,000,000 EC on the same day. Each price fits in an int, but the revenue does not.
// The authors' earnings are not seeded: these tests read only what the buyers paid.
internal static class HighRevenueSeed
{
    public static readonly DateTime Day = new(2026, 11, 5, 12, 0, 0, DateTimeKind.Utc);
    public static readonly Product Expedition = new(
        Guid.NewGuid(), "Polar expedition", WellKnownUsers.ThirdExplorer, 1_100_000_000);

    public static object[] All =>
        [.. BuyExpedition(WellKnownUsers.SeventhExplorer), .. BuyExpedition(WellKnownUsers.EighthExplorer)];

    private static object[] BuyExpedition(Guid buyerId)
    {
        var pricing = new CartPricing(new CouponAllocation());
        var noIds = new HashSet<Guid>();
        var contents = new CartContents(new Dictionary<Guid, CartBundleOffer>(), noIds);
        var wallet = new Wallet(buyerId);
        wallet.Deposit(Expedition.PriceInEc, WellKnownUsers.Administrator, Day);

        var cart = new Cart(buyerId);
        cart.AddItem(Expedition);
        var price = pricing.Price(cart, [], noIds, null, Day, contents);
        var purchase = new CartPurchasing(pricing).Checkout(
            cart, wallet, [], null, new BuyerHistory(noIds, noIds), contents, [], new HashSet<Guid> { Expedition.TourId },
            price.TotalFromWalletInEc, price.Confirmation(cart, contents), Day);

        return [wallet, .. purchase.Tokens];
    }
}
