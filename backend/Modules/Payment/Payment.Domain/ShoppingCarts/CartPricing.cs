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

    // P3: coupons and the Rare discount are applied first, and the gift card then reduces the total left after them.
    public CartPrice Price(
        ShoppingCart cart,
        IReadOnlyCollection<Coupon> coupons,
        IReadOnlySet<Guid> usedCouponIds,
        GiftCard? giftCard,
        DateTime moment, CartContents? contents = null, int subscriptionDiscountPercent = 0)
    {
        var prices = PricesFor(cart, contents);
        var couponAllocation = _allocation.Allocate(cart, coupons, usedCouponIds, DateOnly.FromDateTime(moment), prices);
        var (allocation, subscriptionDiscounts) =
            ApplySubscriptionDiscount(cart, couponAllocation, prices, subscriptionDiscountPercent);
        if (giftCard is null)
        {
            return new CartPrice(allocation, null, prices, subscriptionDiscounts, allocation.TotalInEc, allocation.TotalInEc);
        }

        var reason = NotAppliedReason(cart, giftCard, allocation.TotalInEc, moment);
        if (reason is not null)
        {
            var notApplied = new PricedGiftCard(giftCard.Id, giftCard.Amount, 0, 0, new Dictionary<Guid, int>(), reason);
            return new CartPrice(allocation, notApplied, prices, subscriptionDiscounts, allocation.TotalInEc, allocation.TotalInEc);
        }

        // P2: the card is spent in full, the total never drops below 0 and the rest of the card is lost.
        var applied = (int)Math.Min(giftCard.Amount, allocation.TotalInEc);
        var spread = SpreadOverProducts(cart, allocation, subscriptionDiscounts, prices, applied);
        var priced = new PricedGiftCard(giftCard.Id, giftCard.Amount, applied, giftCard.Amount - applied, spread, null);
        return new CartPrice(
            allocation, priced, prices, subscriptionDiscounts, allocation.TotalInEc, allocation.TotalInEc - applied);
    }

    // Subscription P6, P7: Rare's discount is taken from the price after the tours the buyer owns, rounded
    // down. It does not add up with a coupon: the larger one wins, and on a tie Rare, so that the coupon
    // is not spent. A losing coupon stays on its product and is not moved to another one.
    private static (CouponAllocationResult Coupons, Dictionary<Guid, int> SubscriptionDiscounts) ApplySubscriptionDiscount(
        ShoppingCart cart, CouponAllocationResult allocation, IReadOnlyDictionary<Guid, int> prices, int percent)
    {
        var discounts = new Dictionary<Guid, int>();
        if (percent == 0)
        {
            return (allocation, discounts);
        }

        var coupons = allocation.Coupons.ToList();
        foreach (var item in cart.Items)
        {
            var discount = (int)((long)prices[item.ProductId] * percent / 100);
            var coupon = allocation.AppliedTo(item.ProductId);
            if (discount == 0 || (coupon is not null && coupon.DiscountInEc > discount))
            {
                continue;
            }

            discounts[item.ProductId] = discount;
            if (coupon is not null)
            {
                coupons[coupons.IndexOf(coupon)] = coupon with
                {
                    ProductId = null, DiscountInEc = 0, Reason = CouponNotAppliedReason.BetterSubscriptionDiscount
                };
            }
        }

        var result = new CouponAllocationResult(coupons, 0);
        var total = cart.Items.Sum(item => (long)prices[item.ProductId]
            - (result.AppliedTo(item.ProductId)?.DiscountInEc ?? 0) - discounts.GetValueOrDefault(item.ProductId));
        return (result with { TotalInEc = total }, discounts);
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

    // Each product, in the order it was added, takes at most its price after the coupon or the Rare discount.
    private static Dictionary<Guid, int> SpreadOverProducts(
        ShoppingCart cart, CouponAllocationResult allocation, IReadOnlyDictionary<Guid, int> subscriptionDiscounts,
        IReadOnlyDictionary<Guid, int> prices, int applied)
    {
        var perProduct = new Dictionary<Guid, int>();
        var left = applied;
        foreach (var item in cart.Items.OrderBy(item => item.Sequence))
        {
            var price = prices[item.ProductId] - (allocation.AppliedTo(item.ProductId)?.DiscountInEc ?? 0)
                - subscriptionDiscounts.GetValueOrDefault(item.ProductId);
            var part = Math.Min(left, price);
            if (part > 0)
            {
                perProduct[item.ProductId] = part;
                left -= part;
            }
        }

        return perProduct;
    }
}
