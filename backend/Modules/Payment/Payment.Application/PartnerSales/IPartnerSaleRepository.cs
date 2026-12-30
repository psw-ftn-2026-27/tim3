using Payment.Domain.PartnerSales;

namespace Payment.Application.PartnerSales;

public interface IPartnerSaleRepository
{
    void Add(PartnerSale sale);
}
