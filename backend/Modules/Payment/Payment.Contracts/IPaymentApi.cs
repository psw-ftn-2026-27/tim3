namespace Payment.Contracts;

public interface IPaymentApi
{
    Task CreateProductAsync(Guid tourId, string name, Guid authorId, int priceInEc);

    // Missing products are omitted. A free tour has price 0.
    Task<Dictionary<Guid, int>> GetPricesByTourIdsAsync(List<Guid> tourIds);

    Task<List<Guid>> GetPurchasedTourIdsAsync(Guid buyerId);
    Task<bool> OwnsTourAsync(Guid buyerId, Guid tourId);

    // Null when no trial is offered or the tour has no product. For a tour, one part is one key point.
    Task<int?> GetTrialFreePartsAsync(Guid tourId);
    Task OfferTrialAsync(Guid tourId, Guid authorId, int freeParts);
    Task WithdrawTrialAsync(Guid tourId, Guid authorId);

    // Whether a trial is active or expired is decided at the moment of the call.
    Task<BuyerTourAccess> GetTourAccessAsync(Guid buyerId, Guid tourId);
    Task<TrialStatus> GetTrialStatusAsync(Guid buyerId, Guid tourId);

    // Sales of the whole platform by day, both dates included. Days without a sale are omitted.
    Task<List<DailySales>> GetDailySalesAsync(DateOnly from, DateOnly to);

    // Tours bought on the whole platform in the period, both dates included, with days in UTC.
    // Every tour of a bundle is its own purchase.
    Task<List<TourPurchase>> GetTourPurchasesAsync(DateOnly from, DateOnly to);

    // Sales of the given tours in the period, both dates included, with days in UTC. Every given tour is
    // returned once, with zeros when it was not sold.
    Task<List<TourSales>> GetTourSalesAsync(List<Guid> tourIds, DateOnly from, DateOnly to);
}
