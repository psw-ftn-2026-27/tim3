using Microsoft.EntityFrameworkCore;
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

    public Task<List<Sale>> GetByAuthorIdAsync(Guid authorId)
    {
        return _dbContext.Sales.Where(sale => sale.AuthorId == authorId).ToListAsync();
    }

    public Task<List<Sale>> GetAllAsync()
    {
        return _dbContext.Sales.ToListAsync();
    }

    public void Add(Sale sale)
    {
        _dbContext.Sales.Add(sale);
    }
}
