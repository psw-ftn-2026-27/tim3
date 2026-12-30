namespace Payment.Domain.Wallets;

// The amount due for one cart item before subtracting its coupon, Rare and gift-card allocations.
// DiscountInEc is the coupon's discount; SubscriptionDiscountInEc is Rare's, and only one of them is above 0.
public sealed record PurchaseCharge(
    Guid? TourId, Guid? BundleId, int PriceInEc, int DiscountInEc, int GiftCardInEc, int SubscriptionDiscountInEc = 0)
{
    public int FromWalletInEc => PaidInEc - GiftCardInEc;

    // P2: what the buyer paid after the discounts, a gift card included. The author's share is taken
    // from it, so the author bears Rare's discount (Subscription P8).
    public int PaidInEc => PriceInEc - DiscountInEc - SubscriptionDiscountInEc;
}
