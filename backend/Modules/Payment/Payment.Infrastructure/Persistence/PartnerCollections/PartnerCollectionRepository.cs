using Microsoft.EntityFrameworkCore;
using Payment.Application.PartnerCollections;
using Payment.Domain.PartnerCollections;

namespace Payment.Infrastructure.Persistence.PartnerCollections;

internal sealed class PartnerCollectionRepository : IPartnerCollectionRepository
{
    private readonly PaymentDbContext _dbContext;

    public PartnerCollectionRepository(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<PartnerCollection?> GetByIdAsync(Guid collectionId, Guid partnerId)
    {
        return _dbContext.PartnerCollections
            .SingleOrDefaultAsync(collection => collection.Id == collectionId && collection.PartnerId == partnerId);
    }

    public Task<PartnerCollection?> GetByPublicCodeAsync(Guid code)
    {
        return _dbContext.PartnerCollections.SingleOrDefaultAsync(collection => collection.PublicCode == code);
    }

    public void Add(PartnerCollection collection)
    {
        _dbContext.PartnerCollections.Add(collection);
    }
}
