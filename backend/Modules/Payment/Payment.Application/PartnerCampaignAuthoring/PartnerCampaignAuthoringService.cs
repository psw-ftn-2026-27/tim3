using Payment.Application.PartnerCampaigns;
using Payment.Application.Products;
using Payment.Domain.PartnerCampaigns;
using Shared.Domain.Exceptions;

namespace Payment.Application.PartnerCampaignAuthoring;

public sealed class PartnerCampaignAuthoringService
{
    private readonly IPartnerCampaignRepository _campaigns;
    private readonly IProductRepository _products;
    private readonly ITourAvailability _tourAvailability;
    private readonly PartnerCampaignCreation _creation;
    private readonly IUnitOfWork _unitOfWork;

    public PartnerCampaignAuthoringService(
        IPartnerCampaignRepository campaigns,
        IProductRepository products,
        ITourAvailability tourAvailability,
        PartnerCampaignCreation creation,
        IUnitOfWork unitOfWork)
    {
        _campaigns = campaigns;
        _products = products;
        _tourAvailability = tourAvailability;
        _creation = creation;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> CreateCampaignAsync(Guid authorId, CreatePartnerCampaignDto dto)
    {
        var period = new CampaignPeriod(dto.StartsOn, dto.EndsOn);
        var commission = new CommissionRate(dto.CommissionPercent);
        // Read product revisions before reading campaigns so concurrent inserts cannot pass
        // validation against older campaigns but newer product revisions.
        var products = await _products.GetByIdsAsync(dto.ProductIds);
        var availableTours = await _tourAvailability.GetAvailableTourIdsAsync(products.Select(product => product.TourId));
        var existingCampaigns = await _campaigns.GetForProductsAsync(dto.ProductIds);

        var campaign = _creation.Create(
            authorId, dto.Name, period, commission, dto.ProductIds, products, availableTours, existingCampaigns, DateTime.UtcNow);
        _campaigns.Add(campaign);
        await _unitOfWork.SaveChangesAsync();
        return campaign.Id;
    }

    public async Task EndCampaignAsync(Guid authorId, Guid campaignId)
    {
        var campaign = await _campaigns.GetByIdAsync(campaignId, authorId)
            ?? throw new NotFoundException("The campaign was not found.");
        campaign.EndEarly(DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }
}
