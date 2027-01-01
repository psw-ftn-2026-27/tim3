namespace Payment.Application.ShoppingCart;

public sealed record CheckoutDto(long SeenTotalInEc, CartConfirmationDto? Confirmation = null);

public sealed record CartConfirmationDto(Guid? AppliedGiftCardId, int UnusedGiftCardInEc, CartConfirmationLineDto[] Items);

public sealed record CartConfirmationLineDto(
    Guid ProductId,
    int PriceInEc,
    int OwnershipDiscountInEc,
    Guid? CouponId,
    int CouponDiscountInEc,
    int SubscriptionDiscountInEc,
    int GiftCardInEc,
    Guid[] TourIdsToAcquire);
