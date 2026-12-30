using Payment.Application.PartnerCollections;
using Payment.Application.Products;
using Shared.Domain.Exceptions;

namespace Payment.Application.PartnerCollectionBrowsing;

public sealed class PartnerCollectionBrowsingQueries
{
    private readonly IPartnerCollectionReadRepository _collections;
    private readonly ITourAvailability _availability;

    public PartnerCollectionBrowsingQueries(IPartnerCollectionReadRepository collections, ITourAvailability availability)
    {
        _collections = collections;
        _availability = availability;
    }

    public async Task<PublishedPartnerCollectionDto> GetPublishedCollectionAsync(Guid code)
    {
        var collection = await _collections.GetPublishedByCodeAsync(code)
            ?? throw new NotFoundException("The collection is no longer available.");
        var available = await _availability.GetAvailableTourIdsAsync(
            collection.Recommendations.Select(recommendation => recommendation.TourId));
        return collection with
        {
            Recommendations = collection.Recommendations.Where(recommendation => available.Contains(recommendation.TourId)).ToList()
        };
    }
}
