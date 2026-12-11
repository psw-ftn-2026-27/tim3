using Shared.Domain;

namespace Payment.Application.Bundles;

public interface IBundleReadRepository
{
    Task<PageResult<BundleSummaryDto>> GetByAuthorAsync(Guid authorId, int page, int pageSize);
    Task<BundleDetailsDto?> GetByIdAsync(Guid bundleId, Guid authorId);
    Task<List<BundleCatalogCandidateDto>> GetPublishedCandidatesAsync(string name);
    Task<BundleDetailsDto?> GetDetailsAsync(Guid bundleId);
    Task<BundleDetailsDto?> GetPublishedDetailsAsync(Guid bundleId);
}
