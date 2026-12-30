using Payment.Domain.PartnerCampaigns;
using Payment.Domain.Products;
using Shared.Domain.Exceptions;

namespace Payment.Domain.PartnerCollections;

public sealed class PartnerRecommendationSelection
{
    public void AddRecommendation(PartnerCollection collection, Product product, PartnerCampaign? campaign,
        bool isTourAvailable, DateTime now)
    {
        if (product.AuthorId == collection.PartnerId || product.BundleId is not null || product.PriceInEc <= 0)
        {
            throw new DomainException("Choose a paid tour from another author.");
        }

        if (campaign is null || campaign.AuthorId != product.AuthorId
            || !campaign.ProductIds.Contains(product.Id) || campaign.StatusAt(now) != PartnerCampaignStatus.Active)
        {
            throw new DomainException("The partner offer has expired.");
        }

        if (!isTourAvailable)
        {
            throw new DomainException("The selected tour is no longer available.");
        }

        collection.AddRecommendation(product.Id);
    }
}
