using Payment.Contracts;
using Recommendations.Tests.Integration.Seeds;

namespace Recommendations.Tests.Integration;

// Stands in for Payment at the contract boundary, like FakeSocialApi for Social. Recommendations reads
// only the purchases.
public sealed class FakePaymentApi : IPaymentApi
{
    public Task<List<TourPurchase>> GetTourPurchasesAsync(DateOnly from, DateOnly to)
    {
        var purchases = TourLinkStubSeed.Purchases
            .Where(purchase => DateOnly.FromDateTime(purchase.PurchasedAt) >= from
                && DateOnly.FromDateTime(purchase.PurchasedAt) <= to)
            .ToList();
        return Task.FromResult(purchases);
    }

    public Task CreateProductAsync(Guid tourId, string name, Guid authorId, int priceInEc) =>
        throw new NotSupportedException();

    public Task<Dictionary<Guid, int>> GetPricesByTourIdsAsync(List<Guid> tourIds) =>
        throw new NotSupportedException();

    public Task<List<Guid>> GetPurchasedTourIdsAsync(Guid buyerId) => throw new NotSupportedException();

    public Task<bool> OwnsTourAsync(Guid buyerId, Guid tourId) => throw new NotSupportedException();

    public Task<int?> GetTrialFreePartsAsync(Guid tourId) => throw new NotSupportedException();

    public Task OfferTrialAsync(Guid tourId, Guid authorId, int freeParts) => throw new NotSupportedException();

    public Task WithdrawTrialAsync(Guid tourId, Guid authorId) => throw new NotSupportedException();

    public Task<BuyerTourAccess> GetTourAccessAsync(Guid buyerId, Guid tourId) => throw new NotSupportedException();

    public Task<TrialStatus> GetTrialStatusAsync(Guid buyerId, Guid tourId) => throw new NotSupportedException();

    public Task<List<DailySales>> GetDailySalesAsync(DateOnly from, DateOnly to) => throw new NotSupportedException();

    public Task<List<TourSales>> GetTourSalesAsync(List<Guid> tourIds, DateOnly from, DateOnly to) =>
        throw new NotSupportedException();
}
