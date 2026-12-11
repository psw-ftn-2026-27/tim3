using Payment.Domain.Products;

namespace Payment.Application.Products;

public interface IProductRepository
{
    Task<Product?> GetByTourIdAsync(Guid tourId);
    Task<Product?> GetByBundleIdAsync(Guid bundleId);
    Task<List<Product>> GetBundleOffersAsync(IReadOnlyCollection<Guid> bundleIds);
    Task<List<Product>> GetToursByAuthorIdAsync(Guid authorId);
    Task<List<Product>> GetByIdsAsync(IReadOnlyCollection<Guid> productIds);
    void Add(Product product);
}
