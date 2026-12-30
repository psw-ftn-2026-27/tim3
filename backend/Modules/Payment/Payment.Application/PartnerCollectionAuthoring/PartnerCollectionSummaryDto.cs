using Payment.Domain.PartnerCollections;

namespace Payment.Application.PartnerCollectionAuthoring;

public sealed record PartnerCollectionSummaryDto(
    Guid Id,
    string Name,
    string Description,
    PartnerCollectionStatus Status,
    Guid? PublicCode,
    int RecommendationCount);
