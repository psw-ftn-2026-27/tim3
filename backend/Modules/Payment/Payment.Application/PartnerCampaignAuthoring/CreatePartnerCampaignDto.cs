namespace Payment.Application.PartnerCampaignAuthoring;

public sealed record CreatePartnerCampaignDto(
    string Name, DateOnly StartsOn, DateOnly EndsOn, int CommissionPercent, Guid[] ProductIds);
