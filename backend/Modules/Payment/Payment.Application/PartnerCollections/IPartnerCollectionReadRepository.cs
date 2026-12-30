using Payment.Application.PartnerCollectionAuthoring;
using Payment.Application.PartnerCollectionBrowsing;
using Shared.Domain;

namespace Payment.Application.PartnerCollections;

public interface IPartnerCollectionReadRepository
{
    Task<PageResult<PartnerCollectionSummaryDto>> GetByPartnerAsync(Guid partnerId, int page, int pageSize);
    Task<PartnerCollectionDto?> GetDetailsAsync(Guid collectionId, Guid partnerId);
    Task<PublishedPartnerCollectionDto?> GetPublishedByCodeAsync(Guid code);
}
