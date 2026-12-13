using Payment.Domain.Bundles;
using Payment.Domain.Coupons;
using Payment.Domain.GiftCards;

namespace Payment.Domain.ShoppingCarts;

public sealed class CartPricing
{
    private readonly CouponAllocation _allocation;

    public CartPricing(CouponAllocation allocation)
    {
        _allocation = allocation;
    }

    // P3: coupons are applied first, and the gift card then reduces the total left after them.
    public CartPrice Price(
        ShoppingCart cart,
        IReadOnlyCollection<Coupon> coupons,
        IReadOnlySet<Guid> usedCouponIds,
        GiftCard? giftCard,
        DateTime moment, CartContents? contents = null)
    {
        var prices = PricesFor(cart, contents);
        var allocation = _allocation.Allocate(cart, coupons, usedCouponIds, DateOnly.FromDateTime(moment), prices);
        if (giftCard is null)
        {
            return new CartPrice(allocation, null, prices, allocation.TotalInEc, allocation.TotalInEc);
        }

        var reason = NotAppliedReason(cart, giftCard, allocation.TotalInEc, moment);
        if (reason is not null)
        {
            var notApplied = new PricedGiftCard(giftCard.Id, giftCard.Amount, 0, 0, new Dictionary<Guid, int>(), reason);
            return new CartPrice(allocation, notApplied, prices, allocation.TotalInEc, allocation.TotalInEc);
        }

        // P2: the card is spent in full, the total never drops below 0 and the rest of the card is lost.
        var applied = (int)Math.Min(giftCard.Amount, allocation.TotalInEc);
        var priced = new PricedGiftCard(
            giftCard.Id, giftCard.Amount, applied, giftCard.Amount - applied, SpreadOverProducts(cart, allocation, prices, applied), null);
        return new CartPrice(allocation, priced, prices, allocation.TotalInEc, allocation.TotalInEc - applied);
    }

    private static GiftCardNotAppliedReason? NotAppliedReason(
        ShoppingCart cart, GiftCard giftCard, long totalAfterCoupons, DateTime moment)
    {
        if (!giftCard.CanBeUsedBy(cart.UserId, moment))
        {
            return giftCard.StatusAt(moment) switch
            {
                GiftCardStatus.Expired => GiftCardNotAppliedReason.Expired,
                GiftCardStatus.Redeemed => GiftCardNotAppliedReason.Redeemed,
                _ => GiftCardNotAppliedReason.NotRecipient
            };
        }

        // P4: a card is not applied to a cart that costs nothing after the coupons.
        return totalAfterCoupons == 0 ? GiftCardNotAppliedReason.TotalIsZero : null;
    }

    internal static Dictionary<Guid, int> PricesFor(ShoppingCart cart, CartContents? contents)
    {
        return cart.Items.ToDictionary(item => item.ProductId, item => PersonalizedPrice(contents, item));
    }

    private static int PersonalizedPrice(CartContents? contents, OrderItem item)
    {
        if (item.BundleId is null || contents is null)
        {
            return item.PriceInEc;
        }

        return BundlePricing.Personalize(item.PriceInEc,
            contents.ToursFor(item).Where(tour => contents.OwnsTour(tour.TourId)).Select(tour => tour.PriceInEc));
    }

    // Each product, in the order it was added, takes at most its price after the coupon.
    private static Dictionary<Guid, int> SpreadOverProducts(
        ShoppingCart cart, CouponAllocationResult allocation, IReadOnlyDictionary<Guid, int> prices, int applied)
    {
        var perProduct = new Dictionary<Guid, int>();
        var left = applied;
        foreach (var item in cart.Items.OrderBy(item => item.Sequence))
        {
            var part = Math.Min(left, prices[item.ProductId] - (allocation.AppliedTo(item.ProductId)?.DiscountInEc ?? 0));
            if (part > 0)
            {
                perProduct[item.ProductId] = part;
                left -= part;
            }
        }

        return perProduct;
    }
}
