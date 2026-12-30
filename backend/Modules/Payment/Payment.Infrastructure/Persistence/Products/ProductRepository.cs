using Microsoft.EntityFrameworkCore;
using Payment.Application.Products;
using Payment.Domain.Products;

namespace Payment.Infrastructure.Persistence.Products;

internal sealed class ProductRepository : IProductRepository
{
    private readonly PaymentDbContext _dbContext;

    public ProductRepository(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Product?> GetByTourIdAsync(Guid tourId)
    {
        return _dbContext.Products.SingleOrDefaultAsync(product => product.BundleId == null && product.TourId == tourId);
    }

    public Task<Product?> GetByBundleIdAsync(Guid bundleId)
    {
        return _dbContext.Products.SingleOrDefaultAsync(product => product.BundleId == bundleId);
    }

    public Task<List<Product>> GetBundleOffersAsync(IReadOnlyCollection<Guid> bundleIds)
    {
        return _dbContext.Products
            .Where(product => product.BundleId.HasValue && bundleIds.Contains(product.BundleId.Value))
            .ToListAsync();
    }

    public Task<List<Product>> GetToursByAuthorIdAsync(Guid authorId)
    {
        return _dbContext.Products.Where(product => product.BundleId == null && product.AuthorId == authorId).ToListAsync();
    }

    public Task<List<Product>> GetByIdsAsync(IReadOnlyCollection<Guid> productIds)
    {
        return _dbContext.Products.Where(product => productIds.Contains(product.Id)).ToListAsync();
    }

    public Task<List<Product>> GetByTourIdsAsync(IReadOnlyCollection<Guid> tourIds)
    {
        return _dbContext.Products.Where(product => product.BundleId == null && tourIds.Contains(product.TourId)).ToListAsync();
    }

    public Task<List<Product>> GetByAuthorIdAsync(Guid authorId)
    {
        return _dbContext.Products.Where(product => product.AuthorId == authorId).ToListAsync();
    }

    public void Add(Product product)
    {
        _dbContext.Products.Add(product);
    }
}
