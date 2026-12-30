using Payment.Application.PartnerCampaigns;
using Payment.Application.Products;
using Shared.Domain;

namespace Payment.Application.PartnerCampaignAuthoring;

public sealed class PartnerCampaignAuthoringQueries
{
    private readonly IPartnerCampaignReadRepository _campaigns;
    private readonly IProductReadRepository _products;
    private readonly ITourAvailability _tourAvailability;

    public PartnerCampaignAuthoringQueries(
        IPartnerCampaignReadRepository campaigns, IProductReadRepository products, ITourAvailability tourAvailability)
    {
        _campaigns = campaigns;
        _products = products;
        _tourAvailability = tourAvailability;
    }

    public Task<PageResult<PartnerCampaignDto>> GetMyCampaignsAsync(Guid authorId, int page, int pageSize)
    {
        return _campaigns.GetByAuthorAsync(authorId, Math.Max(1, page), Math.Clamp(pageSize, 1, 100), DateTime.UtcNow);
    }

    public async Task<List<PartnerCampaignProductDto>> GetAvailableProductsAsync(Guid authorId)
    {
        var products = await _products.GetPaidToursForCampaignAsync(authorId);
        var available = await _tourAvailability.GetAvailableTourIdsAsync(products.Select(product => product.TourId));
        return products.Where(product => available.Contains(product.TourId)).ToList();
    }
}
