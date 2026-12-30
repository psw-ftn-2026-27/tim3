using Microsoft.EntityFrameworkCore;
using Payment.Application.PartnerCollectionAuthoring;
using Payment.Application.PartnerCollectionBrowsing;
using Payment.Application.PartnerCollections;
using Payment.Domain.PartnerCollections;
using Shared.Domain;

namespace Payment.Infrastructure.Persistence.PartnerCollections;

internal sealed class PartnerCollectionReadRepository : IPartnerCollectionReadRepository
{
    private readonly PaymentDbContext _dbContext;

    public PartnerCollectionReadRepository(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PageResult<PartnerCollectionSummaryDto>> GetByPartnerAsync(Guid partnerId, int page, int pageSize)
    {
        var query = _dbContext.PartnerCollections.Where(collection => collection.PartnerId == partnerId);
        var totalCount = await query.CountAsync();
        var offset = (int)Math.Min((page - 1L) * pageSize, int.MaxValue);

        var items = await query.OrderBy(collection => collection.Name).ThenBy(collection => collection.Id)
            .Skip(offset).Take(pageSize)
            .Select(collection => new PartnerCollectionSummaryDto(
                collection.Id, collection.Name, collection.Description, collection.Status,
                collection.Status == PartnerCollectionStatus.Published ? collection.PublicCode : null,
                EF.Property<List<Guid>>(collection, "_productIds").Count))
            .ToListAsync();
        return new PageResult<PartnerCollectionSummaryDto>(items, totalCount);
    }

    public Task<Dictionary<Guid, string>> GetNamesAsync(Guid partnerId, IReadOnlyCollection<Guid> collectionIds)
    {
        return _dbContext.PartnerCollections
            .Where(collection => collection.PartnerId == partnerId && collectionIds.Contains(collection.Id))
            .Select(collection => new { collection.Id, collection.Name })
            .ToDictionaryAsync(collection => collection.Id, collection => collection.Name);
    }

    public Task<PartnerCollectionDto?> GetDetailsAsync(Guid collectionId, Guid partnerId)
    {
        return ReadCollectionAsync(_dbContext.PartnerCollections
            .Where(collection => collection.Id == collectionId && collection.PartnerId == partnerId));
    }

    public async Task<PublishedPartnerCollectionDto?> GetPublishedByCodeAsync(Guid code)
    {
        var collection = await ReadCollectionAsync(_dbContext.PartnerCollections
            .Where(collection => collection.PublicCode == code && collection.Status == PartnerCollectionStatus.Published));
        return collection is null ? null : new PublishedPartnerCollectionDto(
            collection.Name, collection.Description, collection.Recommendations);
    }

    private async Task<PartnerCollectionDto?> ReadCollectionAsync(IQueryable<PartnerCollection> query)
    {
        var collection = await query.Select(collection => new
        {
            collection.Id,
            collection.Name,
            collection.Description,
            collection.Status,
            collection.PublicCode,
            ProductIds = EF.Property<List<Guid>>(collection, "_productIds")
        }).SingleOrDefaultAsync();
        if (collection is null)
        {
            return null;
        }

        var products = await _dbContext.Products
            .Where(product => collection.ProductIds.Contains(product.Id))
            .Select(product => new PartnerCollectionRecommendationDto(product.Id, product.TourId, product.Name, product.PriceInEc))
            .ToDictionaryAsync(product => product.ProductId);
        var recommendations = collection.ProductIds.Where(products.ContainsKey).Select(id => products[id]).ToList();
        var code = collection.Status == PartnerCollectionStatus.Published ? collection.PublicCode : null;
        return new PartnerCollectionDto(
            collection.Id, collection.Name, collection.Description, collection.Status, code, recommendations);
    }
}
