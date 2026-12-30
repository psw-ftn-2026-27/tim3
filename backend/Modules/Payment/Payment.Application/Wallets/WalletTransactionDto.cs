using Payment.Domain.Subscriptions;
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
    bool IsReversed = false,
    string? ProductName = null,
    int? PaidInEc = null,
    int? AuthorSharePercent = null,
    int? PartnerCommissionInEc = null,
    SubscriptionTier? SubscriptionTier = null,
    int SubscriptionDiscountInEc = 0,
    DateTime? PeriodStartsAt = null,
    DateTime? PeriodEndsAt = null,
    int? PayoutTourCount = null);
