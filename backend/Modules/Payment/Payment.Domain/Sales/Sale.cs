using Payment.Domain.PartnerSales;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Payment.Domain.Sales;

// One sale of one product. It records the platform's share (P4), which is in no wallet.
public sealed class Sale : AggregateRoot
{
    public Guid ProductId { get; private set; }
    public Guid AuthorId { get; private set; }
    public Guid BuyerId { get; private set; }
    public DateTime SoldAt { get; private set; }
    public RevenueSplit Split { get; private set; } = null!;

    private Sale() { }

    internal Sale(Guid productId, Guid authorId, Guid buyerId, int paidInEc, DateTime soldAt) : base(Guid.NewGuid())
    {
        if (productId == Guid.Empty || authorId == Guid.Empty || buyerId == Guid.Empty)
        {
            throw new DomainException("A sale must have a product, an author and a buyer.");
        }

        if (paidInEc <= 0)
        {
            throw new DomainException("A sale requires a paid amount.");
        }

        ProductId = productId;
        AuthorId = authorId;
        BuyerId = buyerId;
        SoldAt = soldAt;
        Split = new RevenueSplit(paidInEc);
    }

    // Called before the author's earnings are added, so the wallet gets the share after the commission.
    internal void PayPartnerCommission(PartnerSale partnerSale)
    {
        if (partnerSale.ProductId != ProductId || partnerSale.BuyerId != BuyerId || partnerSale.AuthorId != AuthorId)
        {
            throw new DomainException("The partner sale belongs to another sale.");
        }

        Split = new RevenueSplit(Split.PaidInEc, partnerSale.CommissionInEc);
    }
}
