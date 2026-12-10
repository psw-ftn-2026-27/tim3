namespace Payment.Domain.ShoppingCarts;

public sealed record BuyerHistory(IReadOnlySet<Guid> PurchasedBundleIds, IReadOnlySet<Guid> UsedCouponIds);
