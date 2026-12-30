using Microsoft.EntityFrameworkCore;
using Payment.Application.PartnerCampaigns;
using Payment.Domain.PartnerCampaigns;

namespace Payment.Infrastructure.Persistence.PartnerCampaigns;

internal sealed class PartnerCampaignRepository : IPartnerCampaignRepository
{
    private readonly PaymentDbContext _dbContext;

    public PartnerCampaignRepository(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<PartnerCampaign?> GetByIdAsync(Guid campaignId, Guid authorId)
    {
        return _dbContext.PartnerCampaigns
            .SingleOrDefaultAsync(campaign => campaign.Id == campaignId && campaign.AuthorId == authorId);
    }

    public Task<List<PartnerCampaign>> GetForProductsAsync(Guid[] productIds)
    {
        return _dbContext.PartnerCampaigns
            .Where(campaign => EF.Property<List<Guid>>(campaign, "_productIds").Intersect(productIds).Any())
            .ToListAsync();
    }

    public void Add(PartnerCampaign campaign)
    {
        _dbContext.PartnerCampaigns.Add(campaign);
    }
}
