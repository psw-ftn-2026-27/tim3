namespace Payment.Domain.ShoppingCarts;

// One entered coupon, either applied to a product or not applied for Reason.
public sealed record AllocatedCoupon(Guid CouponId, Guid? ProductId, int DiscountInEc, CouponNotAppliedReason? Reason);

public sealed record CouponAllocationResult(IReadOnlyList<AllocatedCoupon> Coupons, long TotalInEc)
{
    public AllocatedCoupon? AppliedTo(Guid productId)
    {
        return Coupons.SingleOrDefault(coupon => coupon.ProductId == productId);
    }
}
