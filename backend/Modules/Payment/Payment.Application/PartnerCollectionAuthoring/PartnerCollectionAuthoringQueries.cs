using Identity.Contracts;
using Payment.Application.PartnerCampaigns;
using Payment.Application.PartnerCollections;
using Payment.Application.Products;
using Payment.Domain.PartnerCampaigns;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Payment.Application.PartnerCollectionAuthoring;

public sealed class PartnerCollectionAuthoringQueries
{
    private readonly IPartnerCollectionReadRepository _collections;
    private readonly IPartnerCampaignReadRepository _campaigns;
    private readonly ITourAvailability _tourAvailability;
    private readonly IIdentityApi _identityApi;

    public PartnerCollectionAuthoringQueries(
        IPartnerCollectionReadRepository collections,
        IPartnerCampaignReadRepository campaigns,
        ITourAvailability tourAvailability,
        IIdentityApi identityApi)
    {
        _collections = collections;
        _campaigns = campaigns;
        _tourAvailability = tourAvailability;
        _identityApi = identityApi;
    }

    public Task<PageResult<PartnerCollectionSummaryDto>> GetMyCollectionsAsync(Guid partnerId, int page, int pageSize)
    {
        return _collections.GetByPartnerAsync(partnerId, Math.Max(1, page), Math.Clamp(pageSize, 1, 100));
    }

    public async Task<PartnerCollectionDto> GetMyCollectionAsync(Guid partnerId, Guid collectionId)
    {
        return await _collections.GetDetailsAsync(collectionId, partnerId)
            ?? throw new NotFoundException("The collection was not found.");
    }

    public async Task<PageResult<PartnerOfferDto>> SearchPartnerOffersAsync(
        Guid partnerId, string? search, bool sortByCommission, int page, int pageSize)
    {
        var offers = await _campaigns.GetOfferCandidatesAsync(partnerId, DateTime.UtcNow);
        var activeOffers = offers.Where(offer => offer.Status == PartnerCampaignStatus.Active).ToList();
        var available = await _tourAvailability.GetAvailableTourIdsAsync(activeOffers.Select(offer => offer.TourId));
        var availableOffers = activeOffers.Where(offer => available.Contains(offer.TourId)).ToList();
        var authors = await _identityApi.GetDisplayNamesAsync(availableOffers.Select(offer => offer.AuthorId).Distinct().ToList());
        var authorNames = authors.ToDictionary(author => author.UserId, author => author.DisplayName);
        var searchText = search?.Trim() ?? "";

        var matchingOffers = availableOffers
            .Select(offer => ToOffer(offer, authorNames.GetValueOrDefault(offer.AuthorId, "Unknown author")))
            .Where(offer => offer.Name.Contains(searchText, StringComparison.OrdinalIgnoreCase)
                || offer.AuthorName.Contains(searchText, StringComparison.OrdinalIgnoreCase))
            .ToList();
        var ordered = sortByCommission
            ? matchingOffers.OrderByDescending(offer => offer.EstimatedCommissionInEc).ThenBy(offer => offer.Name)
            : matchingOffers.OrderBy(offer => offer.Name);
        var size = Math.Clamp(pageSize, 1, 100);
        var offset = (int)Math.Min((Math.Max(1, page) - 1L) * size, int.MaxValue);
        var items = ordered.ThenBy(offer => offer.ProductId).Skip(offset).Take(size).ToList();
        return new PageResult<PartnerOfferDto>(items, matchingOffers.Count);
    }

    private static PartnerOfferDto ToOffer(PartnerOfferCandidateDto offer, string authorName)
    {
        var commission = new CommissionRate(offer.CommissionPercent);
        return new PartnerOfferDto(offer.ProductId, offer.TourId, offer.CampaignId, offer.Name, authorName,
            offer.PriceInEc, commission.Percent, commission.CalculateInEc(offer.PriceInEc));
    }
}
