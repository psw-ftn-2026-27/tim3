using Payment.Domain.Sales;

namespace Payment.Application.Sales;

public interface ISaleRepository
{
    void Add(Sale sale);
}
