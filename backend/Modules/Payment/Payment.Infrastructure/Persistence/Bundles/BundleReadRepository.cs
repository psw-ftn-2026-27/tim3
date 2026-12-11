using Microsoft.EntityFrameworkCore;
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

    public Task<BundleDetailsDto?> GetByIdAsync(Guid bundleId, Guid authorId)
    {
        return ReadDetailsAsync(_dbContext.Bundles.Where(bundle => bundle.Id == bundleId && bundle.AuthorId == authorId));
    }

    public async Task<List<BundleCatalogCandidateDto>> GetPublishedCandidatesAsync(string name)
    {
        var normalizedName = name.ToUpperInvariant();
        var bundles = await ProjectRows(PublishedOffers()
            .Where(bundle => bundle.Name.ToUpper().Contains(normalizedName))).ToListAsync();
        if (bundles.Count == 0)
        {
            return [];
        }

        var tours = await ReadToursAsync(bundles.SelectMany(bundle => bundle.ProductIds).Distinct().ToArray());
        return bundles.Where(bundle => bundle.ProductIds.All(tours.ContainsKey))
            .Select(bundle =>
            {
                var members = bundle.ProductIds.Select(id => tours[id]).ToList();
                return new BundleCatalogCandidateDto(ToSummary(bundle, members), members.Select(tour => tour.TourId).ToList());
            })
            .ToList();
    }

    public Task<BundleDetailsDto?> GetDetailsAsync(Guid bundleId)
    {
        return ReadDetailsAsync(_dbContext.Bundles.Where(bundle => bundle.Id == bundleId));
    }

    public Task<BundleDetailsDto?> GetPublishedDetailsAsync(Guid bundleId)
    {
        return ReadDetailsAsync(PublishedOffers().Where(bundle => bundle.Id == bundleId));
    }

    private IQueryable<Bundle> PublishedOffers()
    {
        return _dbContext.Bundles.Where(bundle => bundle.Status == BundleStatus.Published
            && _dbContext.Products.Any(product => product.BundleId == bundle.Id && !product.IsWithdrawn));
    }

    private async Task<BundleDetailsDto?> ReadDetailsAsync(IQueryable<Bundle> query)
    {
        var bundle = await ProjectRows(query).SingleOrDefaultAsync();
        if (bundle is null)
        {
            return null;
        }

        var products = await ReadToursAsync(bundle.ProductIds.ToArray());
        if (products.Count != bundle.ProductIds.Count)
        {
            return null;
        }

        var tours = bundle.ProductIds.Select(id => products[id]).ToList();
        return new BundleDetailsDto(ToSummary(bundle, tours), tours);
    }

    private Task<Dictionary<Guid, BundleTourDto>> ReadToursAsync(Guid[] productIds)
    {
        return _dbContext.Products.Where(product => product.BundleId == null && productIds.Contains(product.Id))
            .Select(product => new BundleTourDto(product.Id, product.TourId, product.Name, product.PriceInEc))
            .ToDictionaryAsync(product => product.ProductId);
    }

    private static IQueryable<BundleRow> ProjectRows(IQueryable<Bundle> query)
    {
        return query.Select(bundle => new BundleRow(bundle.Id, bundle.Name, bundle.Description, bundle.PriceInEc,
            bundle.Status, EF.Property<List<Guid>>(bundle, "_productIds")));
    }

    private static BundleSummaryDto ToSummary(BundleRow bundle, List<BundleTourDto> tours)
    {
        return new BundleSummaryDto(bundle.Id, bundle.Name, bundle.Description, bundle.PriceInEc, bundle.Status,
            tours.Count, tours.Sum(tour => (long)tour.PriceInEc));
    }

    private IQueryable<BundleSummaryDto> ProjectSummaries(IQueryable<Bundle> query)
    {
        return query.Select(bundle => new BundleSummaryDto(
            bundle.Id, bundle.Name, bundle.Description, bundle.PriceInEc, bundle.Status,
            EF.Property<List<Guid>>(bundle, "_productIds").Count,
            _dbContext.Products.Where(product => EF.Property<List<Guid>>(bundle, "_productIds").Contains(product.Id))
                .Sum(product => (long)product.PriceInEc)));
    }

    private sealed record BundleRow(
        Guid Id, string Name, string Description, int PriceInEc, BundleStatus Status, List<Guid> ProductIds);
}
