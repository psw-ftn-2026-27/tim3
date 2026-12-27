using Payment.Application.Products;
using Payment.Application.ShoppingCart;
using Payment.Application.TourOffering;
using Payment.Application.TourTrial;
using Payment.Application.Wallets;
using Payment.Contracts;

namespace Payment.Application;

public sealed class PaymentApi : IPaymentApi
{
    private readonly TourOfferingService _tourOfferingService;
    private readonly TourOfferingQueries _tourOfferingQueries;
    private readonly IProductReadRepository _productReadRepository;
    private readonly ITourPurchaseTokenRepository _purchaseTokens;
    private readonly TourTrialQueries _tourTrialQueries;
    private readonly IWalletReadRepository _walletReadRepository;

    public PaymentApi(
        TourOfferingService tourOfferingService,
        TourOfferingQueries tourOfferingQueries,
        IProductReadRepository productReadRepository,
        ITourPurchaseTokenRepository purchaseTokens,
        TourTrialQueries tourTrialQueries,
        IWalletReadRepository walletReadRepository)
    {
        _tourOfferingService = tourOfferingService;
        _tourOfferingQueries = tourOfferingQueries;
        _productReadRepository = productReadRepository;
        _purchaseTokens = purchaseTokens;
        _tourTrialQueries = tourTrialQueries;
        _walletReadRepository = walletReadRepository;
    }

    public Task CreateProductAsync(Guid tourId, string name, Guid authorId, int priceInEc)
    {
        return _tourOfferingService.CreateProductAsync(tourId, name, authorId, priceInEc);
    }

    public Task<Dictionary<Guid, int>> GetPricesByTourIdsAsync(List<Guid> tourIds)
    {
        return _productReadRepository.GetPricesByTourIdsAsync(tourIds);
    }

    public Task<List<Guid>> GetPurchasedTourIdsAsync(Guid buyerId)
    {
        return _purchaseTokens.GetPurchasedTourIdsAsync(buyerId);
    }

    public Task<bool> OwnsTourAsync(Guid buyerId, Guid tourId)
    {
        return _purchaseTokens.ExistsAsync(buyerId, tourId);
    }

    public Task<int?> GetTrialFreePartsAsync(Guid tourId)
    {
        return _tourOfferingQueries.GetTrialFreePartsAsync(tourId);
    }

    public Task OfferTrialAsync(Guid tourId, Guid authorId, int freeParts)
    {
        return _tourOfferingService.OfferTrialAsync(tourId, authorId, freeParts);
    }

    public Task WithdrawTrialAsync(Guid tourId, Guid authorId)
    {
        return _tourOfferingService.WithdrawTrialAsync(tourId, authorId);
    }

    public Task<BuyerTourAccess> GetTourAccessAsync(Guid buyerId, Guid tourId)
    {
        return _tourTrialQueries.GetTourAccessAsync(buyerId, tourId);
    }

    public Task<TrialStatus> GetTrialStatusAsync(Guid buyerId, Guid tourId)
    {
        return _tourTrialQueries.GetTrialStatusAsync(buyerId, tourId);
    }

    public async Task<List<DailySales>> GetDailySalesAsync(DateOnly from, DateOnly to)
    {
        var revenue = await _walletReadRepository.GetRevenueByDayAsync(from, to);
        var soldTours = await _purchaseTokens.CountByDayAsync(from, to);

        return revenue.Keys.Union(soldTours.Keys)
            .Order()
            .Select(date => new DailySales(date, revenue.GetValueOrDefault(date), soldTours.GetValueOrDefault(date)))
            .ToList();
    }

    public async Task<List<TourPurchase>> GetTourPurchasesAsync(DateOnly from, DateOnly to)
    {
        var purchases = await _purchaseTokens.GetPurchasesAsync(from, to);
        return purchases
            .Select(purchase => new TourPurchase(purchase.BuyerId, purchase.TourId, purchase.PurchasedAt))
            .ToList();
    }

    public async Task<List<TourSales>> GetTourSalesAsync(List<Guid> tourIds, DateOnly from, DateOnly to)
    {
        var revenue = await _walletReadRepository.GetRevenueByTourAsync(tourIds, from, to);
        var soldTours = await _purchaseTokens.CountByTourAsync(tourIds, from, to);

        return tourIds
            .Distinct()
            .Select(tourId => new TourSales(tourId, revenue.GetValueOrDefault(tourId), soldTours.GetValueOrDefault(tourId)))
            .ToList();
    }
}
