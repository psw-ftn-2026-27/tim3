namespace Payment.Application.ShoppingCart;

public sealed record TourPurchaseDto(Guid BuyerId, Guid TourId, DateTime PurchasedAt);
