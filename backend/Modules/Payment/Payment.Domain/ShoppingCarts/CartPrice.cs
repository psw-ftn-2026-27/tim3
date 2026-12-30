namespace Payment.Domain.ShoppingCarts;

public sealed record PricedGiftCard(
    Guid GiftCardId,
    int AmountInEc,
    int AppliedInEc,
    int UnusedInEc,
    IReadOnlyDictionary<Guid, int> AppliedPerProduct,
    GiftCardNotAppliedReason? Reason)
{
    public bool IsApplied => Reason is null;
}

public sealed record CartPrice(
    CouponAllocationResult Coupons,
    PricedGiftCard? GiftCard,
    IReadOnlyDictionary<Guid, int> PersonalizedPrices,
    IReadOnlyDictionary<Guid, int> SubscriptionDiscounts,
    long TotalAfterDiscountsInEc,
    long TotalFromWalletInEc)
{
    public int DiscountOn(Guid productId) => Coupons.AppliedTo(productId)?.DiscountInEc ?? 0;

    public int SubscriptionDiscountOn(Guid productId) => SubscriptionDiscounts.GetValueOrDefault(productId);

    public int GiftCardOn(Guid productId) => GiftCard?.AppliedPerProduct.GetValueOrDefault(productId) ?? 0;

    public CartConfirmation Confirmation(ShoppingCart cart, CartContents contents)
    {
        var lines = cart.Items.OrderBy(item => item.Sequence)
            .Select(item => new CartConfirmationLine(
                item.ProductId,
                item.PriceInEc,
                item.PriceInEc - PersonalizedPrices[item.ProductId],
                Coupons.AppliedTo(item.ProductId)?.CouponId,
                DiscountOn(item.ProductId),
                SubscriptionDiscountOn(item.ProductId),
                GiftCardOn(item.ProductId),
                contents.UnownedToursFor(item).Select(tour => tour.TourId).ToArray()))
            .ToArray();
        return new CartConfirmation(
            GiftCard is { IsApplied: true } ? GiftCard.GiftCardId : null,
            GiftCard?.UnusedInEc ?? 0,
            lines);
    }
}
