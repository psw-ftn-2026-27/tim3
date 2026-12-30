using Payment.Domain.PartnerCampaigns;

namespace Payment.Application.PartnerCampaigns;

public sealed record PartnerOfferCandidateDto(
    Guid ProductId,
    Guid TourId,
    Guid CampaignId,
    Guid AuthorId,
    string Name,
    int PriceInEc,
    int CommissionPercent,
    PartnerCampaignStatus Status);
