namespace Payment.Application.PartnerCampaignAuthoring;

public sealed record PartnerCampaignProductDto(Guid Id, Guid TourId, string Name, int PriceInEc);
