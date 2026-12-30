using Microsoft.EntityFrameworkCore;
using Payment.Application.PartnerCampaignAuthoring;
using Payment.Application.PartnerCampaigns;
using Payment.Domain.PartnerCampaigns;
using Shared.Domain;

namespace Payment.Infrastructure.Persistence.PartnerCampaigns;

internal sealed class PartnerCampaignReadRepository : IPartnerCampaignReadRepository
{
    private readonly PaymentDbContext _dbContext;

    public PartnerCampaignReadRepository(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PageResult<PartnerCampaignDto>> GetByAuthorAsync(Guid authorId, int page, int pageSize, DateTime now)
    {
        var query = _dbContext.PartnerCampaigns.Where(campaign => campaign.AuthorId == authorId);
        var totalCount = await query.CountAsync();
        var offset = (int)Math.Min((page - 1L) * pageSize, int.MaxValue);
        var items = await query
            .OrderByDescending(campaign => campaign.CreatedAt)
            .ThenBy(campaign => campaign.Id)
            .Skip(offset).Take(pageSize)
            .Select(campaign => new PartnerCampaignDto(
                campaign.Id,
                campaign.Name,
                campaign.Period.StartsOn,
                campaign.Period.EndsOn,
                campaign.CommissionRate.Percent,
                PartnerCampaign.StatusAt(campaign.Period.StartsOn, campaign.Period.EndsOn, campaign.EndedAt, now),
                _dbContext.Products
                    .Where(product => EF.Property<List<Guid>>(campaign, "_productIds").Contains(product.Id))
                    .OrderBy(product => product.Name)
                    .ThenBy(product => product.Id)
                    .Select(product => new PartnerCampaignProductDto(product.Id, product.TourId, product.Name, product.PriceInEc))
                    .ToList()))
            .ToListAsync();
        return new PageResult<PartnerCampaignDto>(items, totalCount);
    }
}
