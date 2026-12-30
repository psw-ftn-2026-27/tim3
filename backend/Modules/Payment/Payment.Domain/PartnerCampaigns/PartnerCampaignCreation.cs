using Payment.Domain.Products;
using Shared.Domain.Exceptions;

namespace Payment.Domain.PartnerCampaigns;

public sealed class PartnerCampaignCreation
{
    public PartnerCampaign Create(
        Guid authorId,
        string name,
        CampaignPeriod period,
        CommissionRate commissionRate,
        IReadOnlyCollection<Guid> productIds,
        IReadOnlyCollection<Product> products,
        IReadOnlySet<Guid> availableTourIds,
        IReadOnlyCollection<PartnerCampaign> existingCampaigns,
        DateTime now)
    {
        var campaign = new PartnerCampaign(authorId, name, period, commissionRate, productIds, now);
        if (!campaign.ProductIds.ToHashSet().SetEquals(products.Select(product => product.Id))
            || products.Any(product => product.AuthorId != authorId || product.BundleId is not null
                || product.PriceInEc <= 0 || !availableTourIds.Contains(product.TourId)))
        {
            throw new DomainException("Select only your own available paid tours.");
        }

        if (existingCampaigns.Any(existing => existing.StatusAt(now) != PartnerCampaignStatus.Ended
            && existing.Period.Overlaps(period) && existing.ProductIds.Intersect(campaign.ProductIds).Any()))
        {
            throw new DomainException("A selected tour already has a campaign in this period.");
        }

        foreach (var product in products)
        {
            product.AdvancePartnerCampaignRevision();
        }

        return campaign;
    }
}
