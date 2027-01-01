using Payment.Application.Sales;
using Payment.Domain.Sales;

namespace Payment.Infrastructure.Persistence.Sales;

internal sealed class SaleRepository : ISaleRepository
{
    private readonly PaymentDbContext _dbContext;

    public SaleRepository(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public void Add(Sale sale)
    {
        _dbContext.Sales.Add(sale);
    }
}
