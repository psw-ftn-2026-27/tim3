using Payment.Domain.Products;

namespace Payment.Application.Products;

public interface IProductRepository
{
    Task<Product?> GetByTourIdAsync(Guid tourId);
    Task<Product?> GetByBundleIdAsync(Guid bundleId);
    Task<List<Product>> GetBundleOffersAsync(IReadOnlyCollection<Guid> bundleIds);
    Task<List<Product>> GetToursByAuthorIdAsync(Guid authorId);
    Task<List<Product>> GetByIdsAsync(IReadOnlyCollection<Guid> productIds);
    // The products of these tours, without bundles.
    Task<List<Product>> GetByTourIdsAsync(IReadOnlyCollection<Guid> tourIds);
    // Tours and bundles of the author.
    Task<List<Product>> GetByAuthorIdAsync(Guid authorId);
    void Add(Product product);
}
