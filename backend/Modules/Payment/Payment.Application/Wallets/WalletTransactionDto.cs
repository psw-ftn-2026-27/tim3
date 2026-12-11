using Payment.Domain.Wallets;

namespace Payment.Application.Wallets;

public sealed record WalletTransactionDto(
    Guid Id,
    int Amount,
    DateTime OccurredAt,
    WalletTransactionKind Kind,
    Guid? TourId = null,
    int DiscountInEc = 0,
    int GiftCardInEc = 0,
    Guid? BundleId = null,
    bool IsReversed = false);
