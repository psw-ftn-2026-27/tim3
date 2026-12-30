namespace Payment.Application.PartnerCollections;

public sealed record PartnerCollectionRecommendationDto(Guid ProductId, Guid TourId, string Name, int PriceInEc);
