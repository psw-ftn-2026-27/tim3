using Payment.Domain.Sales;

namespace Payment.Application.Sales;

public interface ISaleRepository
{
    Task<List<Sale>> GetByAuthorIdAsync(Guid authorId);
    Task<List<Sale>> GetAllAsync();
    void Add(Sale sale);
}
