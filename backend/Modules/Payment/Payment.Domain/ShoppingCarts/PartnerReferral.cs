namespace Payment.Domain.ShoppingCarts;

public sealed record PartnerReferral(Guid PartnerId, Guid CollectionId, Guid CampaignId);
