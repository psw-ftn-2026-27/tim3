using Payment.Domain.BundlePurchases;
using Payment.Domain.GiftCards;
using Payment.Domain.ShoppingCarts;
using Payment.Domain.TourPurchases;
using Shared.Tests;
using Cart = Payment.Domain.ShoppingCarts.ShoppingCart;

namespace Payment.Tests.Integration.Seeds;

internal static class BundleCheckoutSeed
{
    public static readonly Cart Funded;
    public static readonly Cart PartlyOwned;
    public static readonly Cart ZeroWithNewTour;
    public static readonly Cart AllOwned;
    public static readonly Cart WithCouponAndGiftCard;
    public static readonly Cart FullyCovered;
    public static readonly Cart Unfunded;
    public static readonly Cart Unavailable;
    public static readonly Cart Archived;
    public static readonly Cart Conflicting;
    public static readonly Cart WithSingleTour;
    public static readonly GiftCard CheckoutGiftCard;
    public static readonly TourPurchaseToken ExplorerFreeWalk;
    public static readonly BundlePurchase PriorPurchase;

    static BundleCheckoutSeed()
    {
        var date = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        var purchasing = new CartPurchasing(new CartPricing(new CouponAllocation()));
        var usedCoupons = new HashSet<Guid>();

        Funded = new Cart(WellKnownUsers.FourthExplorer);
        Funded.AddItem(BundleSeed.CityAndMuseumOffer);
        PartlyOwned = new Cart(WellKnownUsers.SecondExplorer);
        PartlyOwned.AddItem(BundleSeed.CityAndMuseumOffer);
        ZeroWithNewTour = new Cart(WellKnownUsers.SecondExplorer);
        ZeroWithNewTour.AddItem(BundleSeed.CityAndFreeOffer);
        AllOwned = new Cart(WellKnownUsers.Explorer);
        AllOwned.AddItem(BundleSeed.MuseumAndFreeOffer);
        purchasing.EnterCoupon(AllOwned, CouponSeed.AuthorGeneralCoupon, usedCoupons, DateOnly.FromDateTime(date));
        ExplorerFreeWalk = new TourPurchaseToken(WellKnownUsers.Explorer, ProductSeed.FreeWalk.TourId, date);

        CheckoutGiftCard = new GiftCard(WellKnownUsers.SecondExplorer, WellKnownUsers.SeventhExplorer, 10, null, date);
        WithCouponAndGiftCard = new Cart(WellKnownUsers.SeventhExplorer);
        WithCouponAndGiftCard.AddItem(BundleSeed.CityAndMuseumOffer);
        purchasing.EnterCoupon(WithCouponAndGiftCard, CouponSeed.AuthorGeneralCoupon, usedCoupons, DateOnly.FromDateTime(date));
        purchasing.EnterGiftCard(WithCouponAndGiftCard, CheckoutGiftCard, date.AddDays(1));

        FullyCovered = new Cart(WellKnownUsers.SeventhExplorer);
        FullyCovered.AddItem(BundleSeed.CityAndMuseumOffer);
        purchasing.EnterCoupon(FullyCovered, CouponSeed.AuthorGeneralCoupon, usedCoupons, DateOnly.FromDateTime(date));
        purchasing.EnterGiftCard(FullyCovered, GiftCardSeed.CardInGiftCardBuyerCart, date.AddDays(1));

        Unfunded = new Cart(WellKnownUsers.Explorer);
        Unfunded.AddItem(BundleSeed.CityAndMuseumOffer);
        Unavailable = new Cart(WellKnownUsers.FourthExplorer);
        Unavailable.AddItem(BundleCatalogSeed.UnavailableTourOffer);
        Archived = new Cart(WellKnownUsers.FourthExplorer);
        Archived.AddItem(BundleSeed.ArchivedOffer);
        Conflicting = new Cart(WellKnownUsers.FourthExplorer);
        Conflicting.AddItem(ProductSeed.CityWalk);
        Conflicting.AddItem(BundleSeed.CityAndMuseumOffer);
        WithSingleTour = new Cart(WellKnownUsers.FourthExplorer);
        WithSingleTour.AddItem(ProductSeed.CityWalk);

        PriorPurchase = new BundlePurchase(WellKnownUsers.FourthExplorer, BundleSeed.PublishedCityAndMuseum.Id,
            24, date, CouponSeed.AuthorGeneralCoupon.Id);
    }
}
