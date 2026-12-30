using Payment.Domain.BundlePurchases;
using Payment.Domain.Sales;
using Payment.Domain.TourPurchases;

namespace Payment.Domain.ShoppingCarts;

public sealed record CartPurchase(
    IReadOnlyList<TourPurchaseToken> Tokens,
    IReadOnlyList<BundlePurchase> Bundles,
    IReadOnlyList<ReferredTourPurchase> ReferredTours,
    IReadOnlyList<Sale> Sales);
