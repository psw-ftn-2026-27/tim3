using Payment.Domain.PartnerCampaigns;
using Payment.Domain.PartnerCollections;
using Payment.Domain.Products;
using Payment.Domain.ShoppingCarts;
using Shared.Domain.Exceptions;

namespace Payment.Domain.PartnerSales;

public sealed class PartnerSaleEligibility
{
    public PartnerReferral? GetReferral(
        PartnerCollection collection, Product product, IReadOnlyCollection<PartnerCampaign> campaigns, DateTime now)
    {
        if (collection.Status != PartnerCollectionStatus.Published)
        {
            throw new NotFoundException("The collection is no longer available.");
        }

        if (product.BundleId is not null || !collection.ProductIds.Contains(product.Id))
        {
            throw new NotFoundException("The tour is no longer recommended in this collection.");
        }

        var campaign = campaigns.SingleOrDefault(candidate => IsActiveFor(candidate, product.Id, product.AuthorId, now));
        return campaign is null ? null : new PartnerReferral(collection.PartnerId, collection.Id, campaign.Id);
    }

    public PartnerSale? Record(
        ReferredTourPurchase purchase, PartnerCollection? collection, PartnerCampaign? campaign)
    {
        var referral = purchase.Referral;
        if (purchase.FinalPriceInEc <= 0 || purchase.Token.BuyerId == purchase.AuthorId
            || purchase.Token.BuyerId == referral.PartnerId
            || collection is null || collection.Id != referral.CollectionId || collection.PartnerId != referral.PartnerId
            || collection.Status != PartnerCollectionStatus.Published
            || campaign is null || campaign.Id != referral.CampaignId
            || !IsActiveFor(campaign, purchase.ProductId, purchase.AuthorId, purchase.Token.PurchasedAt))
        {
            return null;
        }

        return new PartnerSale(purchase, campaign.CommissionRate);
    }

    private static bool IsActiveFor(PartnerCampaign campaign, Guid productId, Guid authorId, DateTime at) =>
        campaign.AuthorId == authorId && campaign.ProductIds.Contains(productId)
        && campaign.StatusAt(at) == PartnerCampaignStatus.Active;
}
