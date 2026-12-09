using Microsoft.EntityFrameworkCore;
using Payment.Application.Bundles;
using Payment.Domain.Bundles;

namespace Payment.Infrastructure.Persistence.Bundles;

internal sealed class BundleRepository : IBundleRepository
{
    private readonly PaymentDbContext _dbContext;

    public BundleRepository(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Bundle?> GetByIdAsync(Guid bundleId, Guid authorId)
    {
        return _dbContext.Bundles.SingleOrDefaultAsync(bundle => bundle.Id == bundleId && bundle.AuthorId == authorId);
    }

    public Task<List<Bundle>> GetPublishedContainingProductAsync(Guid productId)
    {
        return _dbContext.Bundles.Where(bundle => bundle.Status == BundleStatus.Published
            && EF.Property<List<Guid>>(bundle, "_productIds").Contains(productId)).ToListAsync();
    }

    public void Add(Bundle bundle)
    {
        _dbContext.Bundles.Add(bundle);
    }

    public void Delete(Bundle bundle)
    {
        _dbContext.Bundles.Remove(bundle);
    }
}
