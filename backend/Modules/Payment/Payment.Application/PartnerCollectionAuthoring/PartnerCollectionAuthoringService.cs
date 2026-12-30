using Payment.Application.PartnerCampaigns;
using Payment.Application.PartnerCollections;
using Payment.Application.Products;
using Payment.Domain.PartnerCollections;
using Shared.Domain.Exceptions;

namespace Payment.Application.PartnerCollectionAuthoring;

public sealed class PartnerCollectionAuthoringService
{
    private readonly IPartnerCollectionRepository _collections;
    private readonly IPartnerCampaignRepository _campaigns;
    private readonly IProductRepository _products;
    private readonly ITourAvailability _tourAvailability;
    private readonly PartnerRecommendationSelection _selection;
    private readonly IUnitOfWork _unitOfWork;

    public PartnerCollectionAuthoringService(
        IPartnerCollectionRepository collections,
        IPartnerCampaignRepository campaigns,
        IProductRepository products,
        ITourAvailability tourAvailability,
        PartnerRecommendationSelection selection,
        IUnitOfWork unitOfWork)
    {
        _collections = collections;
        _campaigns = campaigns;
        _products = products;
        _tourAvailability = tourAvailability;
        _selection = selection;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> CreateDraftAsync(Guid partnerId, SavePartnerCollectionDto dto)
    {
        var collection = new PartnerCollection(partnerId, dto.Name, dto.Description);
        _collections.Add(collection);
        await _unitOfWork.SaveChangesAsync();
        return collection.Id;
    }

    public async Task UpdateDetailsAsync(Guid partnerId, Guid collectionId, SavePartnerCollectionDto dto)
    {
        var collection = await GetOwnedCollectionAsync(partnerId, collectionId);
        collection.UpdateDetails(dto.Name, dto.Description);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task AddRecommendationAsync(Guid partnerId, Guid collectionId, AddPartnerRecommendationDto dto)
    {
        var collection = await GetOwnedCollectionAsync(partnerId, collectionId);
        var product = (await _products.GetByIdsAsync([dto.ProductId])).SingleOrDefault()
            ?? throw new NotFoundException("The selected product was not found.");
        var available = await _tourAvailability.GetAvailableTourIdsAsync([product.TourId]);
        var campaign = await _campaigns.GetByIdAsync(dto.CampaignId, product.AuthorId);
        _selection.AddRecommendation(collection, product, campaign, available.Contains(product.TourId), DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task RemoveRecommendationAsync(Guid partnerId, Guid collectionId, Guid productId)
    {
        var collection = await GetOwnedCollectionAsync(partnerId, collectionId);
        collection.RemoveRecommendation(productId);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task MoveRecommendationAsync(
        Guid partnerId, Guid collectionId, Guid productId, MovePartnerRecommendationDto dto)
    {
        var collection = await GetOwnedCollectionAsync(partnerId, collectionId);
        collection.MoveRecommendation(productId, dto.Direction);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task PublishAsync(Guid partnerId, Guid collectionId)
    {
        var collection = await GetOwnedCollectionAsync(partnerId, collectionId);
        collection.Publish();
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task WithdrawAsync(Guid partnerId, Guid collectionId)
    {
        var collection = await GetOwnedCollectionAsync(partnerId, collectionId);
        collection.Withdraw();
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<PartnerCollection> GetOwnedCollectionAsync(Guid partnerId, Guid collectionId)
    {
        return await _collections.GetByIdAsync(collectionId, partnerId)
            ?? throw new NotFoundException("The collection was not found.");
    }
}
