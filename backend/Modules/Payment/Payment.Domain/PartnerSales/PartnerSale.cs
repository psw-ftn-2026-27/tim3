using Payment.Domain.PartnerCampaigns;
using Payment.Domain.ShoppingCarts;
using Shared.Domain;

namespace Payment.Domain.PartnerSales;

public sealed class PartnerSale : AggregateRoot
{
    public Guid PurchaseTokenId { get; private set; }
    public Guid BuyerId { get; private set; }
    public Guid AuthorId { get; private set; }
    public Guid PartnerId { get; private set; }
    public Guid ProductId { get; private set; }
    public Guid TourId { get; private set; }
    public Guid CollectionId { get; private set; }
    public Guid CampaignId { get; private set; }
    public DateTime PurchasedAt { get; private set; }
    public int FinalPriceInEc { get; private set; }
    public int CommissionInEc { get; private set; }

    private PartnerSale() { }

    internal PartnerSale(ReferredTourPurchase purchase, CommissionRate rate) : base(Guid.NewGuid())
    {
        PurchaseTokenId = purchase.Token.Id;
        BuyerId = purchase.Token.BuyerId;
        AuthorId = purchase.AuthorId;
        PartnerId = purchase.Referral.PartnerId;
        ProductId = purchase.ProductId;
        TourId = purchase.Token.TourId;
        CollectionId = purchase.Referral.CollectionId;
        CampaignId = purchase.Referral.CampaignId;
        PurchasedAt = purchase.Token.PurchasedAt;
        FinalPriceInEc = purchase.FinalPriceInEc;
        CommissionInEc = rate.CalculateInEc(purchase.FinalPriceInEc);
    }
}
