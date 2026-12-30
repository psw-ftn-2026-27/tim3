using Payment.Application.PartnerCollections;
using Shared.Domain.Exceptions;

namespace Payment.Application.PartnerCollectionBrowsing;

public sealed class PartnerCollectionBrowsingQueries
{
    private readonly IPartnerCollectionReadRepository _collections;

    public PartnerCollectionBrowsingQueries(IPartnerCollectionReadRepository collections)
    {
        _collections = collections;
    }

    public async Task<PublishedPartnerCollectionDto> GetPublishedCollectionAsync(Guid code)
    {
        return await _collections.GetPublishedByCodeAsync(code)
            ?? throw new NotFoundException("The collection is no longer available.");
    }
}
