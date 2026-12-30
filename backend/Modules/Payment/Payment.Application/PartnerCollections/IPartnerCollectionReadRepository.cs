using Payment.Application.PartnerCollectionAuthoring;
using Payment.Application.PartnerCollectionBrowsing;
using Shared.Domain;

namespace Payment.Application.PartnerCollections;

public interface IPartnerCollectionReadRepository
{
    Task<PageResult<PartnerCollectionSummaryDto>> GetByPartnerAsync(Guid partnerId, int page, int pageSize);
    Task<Dictionary<Guid, string>> GetNamesAsync(Guid partnerId, IReadOnlyCollection<Guid> collectionIds);
    Task<PartnerCollectionDto?> GetDetailsAsync(Guid collectionId, Guid partnerId);
    Task<PublishedPartnerCollectionDto?> GetPublishedByCodeAsync(Guid code);
}
