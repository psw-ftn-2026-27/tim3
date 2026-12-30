using Payment.Domain.ShoppingCarts;

namespace Payment.Application.ShoppingCart;

public sealed record CartTourDto(Guid TourId, string Name, int PriceInEc, bool IsOwned);

public sealed record OrderItemDto(
    Guid ProductId,
    Guid? TourId,
    string Name,
    int PriceInEc,
    int DiscountedPriceInEc,
    Guid? BundleId,
    int OwnershipDiscountInEc,
    int PersonalizedPriceInEc,
    int GiftCardInEc,
    List<CartTourDto> Tours,
    int SubscriptionDiscountInEc);

public sealed record CartCouponDto(
    Guid CouponId,
    string Code,
    bool IsApplied,
    Guid? TourId,
    string? TourName,
    int DiscountInEc,
    CouponNotAppliedReason? NotAppliedReason,
    Guid? ProductId);

public sealed record CartGiftCardDto(
    Guid GiftCardId,
    int AmountInEc,
    bool IsApplied,
    int AppliedInEc,
    int UnusedInEc,
    GiftCardNotAppliedReason? NotAppliedReason);

// DiscountedTotalInEc is the total after coupons and the Rare discount; TotalFromWalletInEc is what is left after the gift card.
public sealed record ShoppingCartDto(
    List<OrderItemDto> Items,
    List<CartCouponDto> Coupons,
    CartGiftCardDto? GiftCard,
    long TotalInEc,
    long DiscountedTotalInEc,
    long TotalFromWalletInEc,
    long OwnershipDiscountInEc,
    CartConfirmationDto Confirmation,
    long SubscriptionDiscountInEc);
