using Microsoft.EntityFrameworkCore;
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

    public Task<List<PartnerSale>> GetByAuthorAsync(Guid authorId, DateTime start, DateTime endExclusive, Guid? campaignId)
    {
        var sales = _dbContext.PartnerSales.AsNoTracking()
            .Where(sale => sale.AuthorId == authorId && sale.PurchasedAt >= start && sale.PurchasedAt < endExclusive);
        if (campaignId is Guid selectedCampaign)
        {
            sales = sales.Where(sale => sale.CampaignId == selectedCampaign);
        }

        return sales.ToListAsync();
    }

    public void Add(PartnerSale sale)
    {
        _dbContext.PartnerSales.Add(sale);
    }
}
