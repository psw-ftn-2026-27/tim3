using Payment.Domain.PartnerCampaigns;

namespace Payment.Application.PartnerCampaignAuthoring;

public sealed record PartnerCampaignDto(
    Guid Id,
    string Name,
    DateOnly StartsOn,
    DateOnly EndsOn,
    int CommissionPercent,
    PartnerCampaignStatus Status,
    List<PartnerCampaignProductDto> Products);
