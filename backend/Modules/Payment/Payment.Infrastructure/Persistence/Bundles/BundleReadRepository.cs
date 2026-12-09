using Microsoft.EntityFrameworkCore;
using Payment.Application.BundleAuthoring;
using Payment.Application.Bundles;
using Payment.Domain.Bundles;
using Shared.Domain;

namespace Payment.Infrastructure.Persistence.Bundles;

internal sealed class BundleReadRepository : IBundleReadRepository
{
    private readonly PaymentDbContext _dbContext;

    public BundleReadRepository(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PageResult<BundleSummaryDto>> GetByAuthorAsync(Guid authorId, int page, int pageSize)
    {
        var query = _dbContext.Bundles.Where(bundle => bundle.AuthorId == authorId);
        var totalCount = await query.CountAsync();
        var offset = (int)Math.Min((page - 1L) * pageSize, int.MaxValue);
        var summaries = await ProjectSummaries(query.OrderBy(bundle => bundle.Name).ThenBy(bundle => bundle.Id)
            .Skip(offset).Take(pageSize)).ToListAsync();
        return new PageResult<BundleSummaryDto>(summaries, totalCount);
    }

    public async Task<BundleDetailsDto?> GetByIdAsync(Guid bundleId, Guid authorId)
    {
        var query = _dbContext.Bundles.Where(bundle => bundle.Id == bundleId && bundle.AuthorId == authorId);
        var stored = await query.Select(bundle => new
        {
            bundle.Id,
            bundle.Name,
            bundle.Description,
            bundle.PriceInEc,
            bundle.Status,
            ProductIds = EF.Property<List<Guid>>(bundle, "_productIds")
        }).SingleOrDefaultAsync();
        if (stored is null)
        {
            return null;
        }

        var products = await _dbContext.Products.Where(product => stored.ProductIds.Contains(product.Id))
            .Select(product => new BundleTourDto(product.Id, product.TourId, product.Name, product.PriceInEc))
            .ToDictionaryAsync(product => product.ProductId);
        var tours = stored.ProductIds.Select(id => products[id]).ToList();
        var summary = new BundleSummaryDto(stored.Id, stored.Name, stored.Description, stored.PriceInEc,
            stored.Status, tours.Count, tours.Sum(tour => (long)tour.PriceInEc));
        return new BundleDetailsDto(summary, tours);
    }

    private IQueryable<BundleSummaryDto> ProjectSummaries(IQueryable<Bundle> query)
    {
        return query.Select(bundle => new BundleSummaryDto(
            bundle.Id, bundle.Name, bundle.Description, bundle.PriceInEc, bundle.Status,
            EF.Property<List<Guid>>(bundle, "_productIds").Count,
            _dbContext.Products.Where(product => EF.Property<List<Guid>>(bundle, "_productIds").Contains(product.Id))
                .Sum(product => (long)product.PriceInEc)));
    }
}
