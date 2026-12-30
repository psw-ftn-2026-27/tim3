using Payment.Application.PartnerCampaignAuthoring;
using Shared.Domain;

namespace Payment.Application.PartnerCampaigns;

public interface IPartnerCampaignReadRepository
{
    Task<PageResult<PartnerCampaignDto>> GetByAuthorAsync(Guid authorId, int page, int pageSize, DateTime now);
}
