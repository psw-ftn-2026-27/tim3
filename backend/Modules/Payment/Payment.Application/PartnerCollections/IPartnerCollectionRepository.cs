using Payment.Domain.PartnerCollections;

namespace Payment.Application.PartnerCollections;

public interface IPartnerCollectionRepository
{
    Task<PartnerCollection?> GetByIdAsync(Guid collectionId, Guid partnerId);
    void Add(PartnerCollection collection);
}
