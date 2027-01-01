using Payment.Domain.Subscriptions;

namespace Payment.Application.TourSubscription;

// Tier is null for Free. NextChargeAt and NextChargeInEc are null when the subscription will not renew.
// RenewsAtIfStartedNow is when a subscription started now would be charged again.
public sealed record SubscriptionDto(
    SubscriptionTier? Tier,
    DateTime? ValidUntil,
    SubscriptionTier? RenewsAs,
    DateTime? NextChargeAt,
    int? NextChargeInEc,
    DateTime? FailedRenewalAt,
    int RareInEc,
    int EpicInEc,
    int RareCartDiscountPercent,
    DateTime RenewsAtIfStartedNow);
