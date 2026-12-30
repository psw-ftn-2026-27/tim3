using Payment.Domain.PartnerSales;

namespace Payment.Application.PartnerSales;

public interface IPartnerSaleRepository
{
    Task<List<PartnerSale>> GetByAuthorAsync(Guid authorId, DateTime start, DateTime endExclusive, Guid? campaignId);
    Task<List<PartnerSale>> GetByPartnerAsync(Guid partnerId, DateTime start, DateTime endExclusive, Guid? collectionId);
    void Add(PartnerSale sale);
}
