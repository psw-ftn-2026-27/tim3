using Payment.Application.PartnerCollections;

namespace Payment.Application.PartnerCollectionBrowsing;

public sealed record PublishedPartnerCollectionDto(
    string Name,
    string Description,
    List<PartnerCollectionRecommendationDto> Recommendations);
