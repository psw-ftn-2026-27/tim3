using Administration.Tests.Integration.Seeds;
using Payment.Contracts;

namespace Administration.Tests.Integration;

// Stands in for Payment at the contract boundary, so Administration's tests control the daily
// sales and the purchases without seeding another module's database. Mirrors the real contract's
// semantics: both dates are included, days without a sale are omitted, and a given tour not sold
// in the period is returned with zeros. Administration calls nothing else.
public sealed class FakePaymentApi : IPaymentApi
{
    public Task<List<DailySales>> GetDailySalesAsync(DateOnly from, DateOnly to)
    {
        var sales = DailySalesStubSeed.All.Where(day => day.Date >= from && day.Date <= to).ToList();
        return Task.FromResult(sales);
    }

    public Task<List<TourPurchase>> GetTourPurchasesAsync(DateOnly from, DateOnly to)
    {
        var purchases = TourPurchaseStubSeed.All
            .Where(purchase => DateOnly.FromDateTime(purchase.PurchasedAt) >= from
                && DateOnly.FromDateTime(purchase.PurchasedAt) <= to)
            .ToList();
        return Task.FromResult(purchases);
    }

    public Task<List<TourSales>> GetTourSalesAsync(List<Guid> tourIds, DateOnly from, DateOnly to)
    {
        var sales = TourPerformanceStubSeed.All
            .Select(tour => tour.Sales)
            .Where(sales => tourIds.Contains(sales.TourId))
            .Select(sales => TourPerformanceStubSeed.IsPeriod(from, to)
                ? sales
                : sales with { RevenueInEc = 0, SoldTours = 0 })
            .ToList();
        return Task.FromResult(sales);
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
}
