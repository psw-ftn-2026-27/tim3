using Payment.Domain.PartnerSales;

namespace Payment.Application.PartnerSales;

public interface IPartnerSaleRepository
{
    Task<List<PartnerSale>> GetByAuthorAsync(Guid authorId, DateTime start, DateTime endExclusive, Guid? campaignId);
    void Add(PartnerSale sale);
}
