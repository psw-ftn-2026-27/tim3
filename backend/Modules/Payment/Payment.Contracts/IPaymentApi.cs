namespace Payment.Contracts;

public interface IPaymentApi
{
    Task CreateProductAsync(Guid tourId, string name, Guid authorId, int priceInEc);

    // Archives published bundles containing the tour. Safe to call again.
    Task ArchiveBundlesContainingTourAsync(Guid tourId);

    // Missing products are omitted. A free tour has price 0.
    Task<Dictionary<Guid, int>> GetPricesByTourIdsAsync(List<Guid> tourIds);

    Task<List<Guid>> GetPurchasedTourIdsAsync(Guid buyerId);
    Task<bool> OwnsTourAsync(Guid buyerId, Guid tourId);
}
