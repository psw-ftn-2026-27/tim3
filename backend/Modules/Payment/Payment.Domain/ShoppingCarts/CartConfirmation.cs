namespace Payment.Domain.ShoppingCarts;

public sealed record CartConfirmationLine(
    Guid ProductId,
    int PriceInEc,
    int OwnershipDiscountInEc,
    Guid? CouponId,
    int CouponDiscountInEc,
    int SubscriptionDiscountInEc,
    int GiftCardInEc,
    Guid[] TourIdsToAcquire)
{
    internal bool Matches(CartConfirmationLine other)
    {
        return ProductId == other.ProductId
            && PriceInEc == other.PriceInEc
            && OwnershipDiscountInEc == other.OwnershipDiscountInEc
            && CouponId == other.CouponId
            && CouponDiscountInEc == other.CouponDiscountInEc
            && SubscriptionDiscountInEc == other.SubscriptionDiscountInEc
            && GiftCardInEc == other.GiftCardInEc
            && TourIdsToAcquire.SequenceEqual(other.TourIdsToAcquire);
    }
}

public sealed record CartConfirmation(Guid? AppliedGiftCardId, int UnusedGiftCardInEc, CartConfirmationLine[] Items)
{
    internal bool Matches(CartConfirmation other)
    {
        return AppliedGiftCardId == other.AppliedGiftCardId
            && UnusedGiftCardInEc == other.UnusedGiftCardInEc
            && Items.Length == other.Items.Length
            && Items.Zip(other.Items).All(pair => pair.First.Matches(pair.Second));
    }
}
