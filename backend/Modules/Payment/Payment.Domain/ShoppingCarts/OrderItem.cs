using Payment.Domain.Products;

namespace Payment.Domain.ShoppingCarts;

public sealed record OrderItem
{
    public Guid ProductId { get; private init; }
    public Guid? TourId { get; private init; }
    public Guid? BundleId { get; private init; }
    public string Name { get; private init; } = null!;
    public int PriceInEc { get; private init; }
    public Guid AuthorId { get; private init; }
    public PartnerReferral? PartnerReferral { get; private init; }
    // Order of adding; decides which of two equally priced items gets a general coupon.
    public long Sequence { get; private init; }

    private OrderItem() { }

    internal OrderItem(Product product, long sequence, PartnerReferral? partnerReferral = null)
    {
        ProductId = product.Id;
        BundleId = product.BundleId;
        TourId = BundleId is null ? product.TourId : null;
        Name = product.Name;
        PriceInEc = product.PriceInEc;
        AuthorId = product.AuthorId;
        Sequence = sequence;
        PartnerReferral = partnerReferral;
    }
}
