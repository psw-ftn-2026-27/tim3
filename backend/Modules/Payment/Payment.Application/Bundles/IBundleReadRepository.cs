using Payment.Application.BundleAuthoring;
using Shared.Domain;

namespace Payment.Application.Bundles;

public interface IBundleReadRepository
{
    Task<PageResult<BundleSummaryDto>> GetByAuthorAsync(Guid authorId, int page, int pageSize);
    Task<BundleDetailsDto?> GetByIdAsync(Guid bundleId, Guid authorId);
}
