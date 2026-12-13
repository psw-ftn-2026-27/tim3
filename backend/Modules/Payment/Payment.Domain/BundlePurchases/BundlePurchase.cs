using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Payment.Domain.BundlePurchases;

public sealed class BundlePurchase : AggregateRoot
{
    public Guid BuyerId { get; private set; }
    public Guid BundleId { get; private set; }
    public int PriceInEc { get; private set; }
    public DateTime PurchasedAt { get; private set; }
    public Guid? CouponId { get; private set; }

    private BundlePurchase() { }

    public BundlePurchase(Guid buyerId, Guid bundleId, int priceInEc, DateTime purchasedAt, Guid? couponId)
        : base(Guid.NewGuid())
    {
        if (buyerId == Guid.Empty || bundleId == Guid.Empty || priceInEc < 0)
        {
            throw new DomainException("A bundle purchase requires a buyer, a bundle and a non-negative price.");
        }

        BuyerId = buyerId;
        BundleId = bundleId;
        PriceInEc = priceInEc;
        PurchasedAt = purchasedAt;
        CouponId = couponId;
    }
}
