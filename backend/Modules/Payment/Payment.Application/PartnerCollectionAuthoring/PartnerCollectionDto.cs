using Payment.Application.PartnerCollections;
using Payment.Domain.PartnerCollections;

namespace Payment.Application.PartnerCollectionAuthoring;

public sealed record PartnerCollectionDto(
    Guid Id,
    string Name,
    string Description,
    PartnerCollectionStatus Status,
    Guid? PublicCode,
    List<PartnerCollectionRecommendationDto> Recommendations);
