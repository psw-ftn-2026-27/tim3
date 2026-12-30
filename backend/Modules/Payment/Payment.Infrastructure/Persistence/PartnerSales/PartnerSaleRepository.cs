using Payment.Application.PartnerSales;
using Payment.Domain.PartnerSales;

namespace Payment.Infrastructure.Persistence.PartnerSales;

internal sealed class PartnerSaleRepository : IPartnerSaleRepository
{
    private readonly PaymentDbContext _dbContext;

    public PartnerSaleRepository(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public void Add(PartnerSale sale)
    {
        _dbContext.PartnerSales.Add(sale);
    }
}
