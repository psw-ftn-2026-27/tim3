namespace Payment.Domain.Wallets;

// The amount due for one cart item before subtracting its coupon and gift-card allocations.
public sealed record PurchaseCharge(Guid? TourId, Guid? BundleId, int PriceInEc, int DiscountInEc, int GiftCardInEc)
{
    public int FromWalletInEc => PriceInEc - DiscountInEc - GiftCardInEc;
}
