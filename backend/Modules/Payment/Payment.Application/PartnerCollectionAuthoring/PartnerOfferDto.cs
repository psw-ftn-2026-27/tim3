namespace Payment.Application.PartnerCollectionAuthoring;

public sealed record PartnerOfferDto(
    Guid ProductId,
    Guid TourId,
    Guid CampaignId,
    string Name,
    string AuthorName,
    int PriceInEc,
    int CommissionPercent,
    int EstimatedCommissionInEc);
