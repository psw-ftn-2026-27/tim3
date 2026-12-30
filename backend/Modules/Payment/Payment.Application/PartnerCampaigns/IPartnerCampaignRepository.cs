using Payment.Domain.PartnerCampaigns;

namespace Payment.Application.PartnerCampaigns;

public interface IPartnerCampaignRepository
{
    Task<PartnerCampaign?> GetByIdAsync(Guid campaignId, Guid authorId);
    Task<List<PartnerCampaign>> GetForProductsAsync(Guid[] productIds);
    void Add(PartnerCampaign campaign);
}
