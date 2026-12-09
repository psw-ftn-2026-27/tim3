using Payment.Domain.Bundles;

namespace Payment.Application.Bundles;

public interface IBundleRepository
{
    Task<Bundle?> GetByIdAsync(Guid bundleId, Guid authorId);
    Task<List<Bundle>> GetPublishedContainingProductAsync(Guid productId);
    void Add(Bundle bundle);
    void Delete(Bundle bundle);
}
