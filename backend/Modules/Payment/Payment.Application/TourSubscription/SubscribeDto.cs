using Payment.Domain.Subscriptions;

namespace Payment.Application.TourSubscription;

// The price the buyer saw in the confirmation; the server only compares it with the current price.
public sealed record SubscribeDto(SubscriptionTier Tier, int SeenPriceInEc);
