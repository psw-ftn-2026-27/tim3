namespace Payment.Contracts;

// One tour bought by one user, on its own or in a bundle. The time is in UTC.
public sealed record TourPurchase(Guid BuyerId, Guid TourId, DateTime PurchasedAt);
