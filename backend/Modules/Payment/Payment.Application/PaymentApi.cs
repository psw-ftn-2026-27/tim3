using Payment.Application.Products;
using Payment.Application.ShoppingCart;
using Payment.Application.TourOffering;
using Payment.Application.TourTrial;
using Payment.Contracts;

namespace Payment.Application;

public sealed class PaymentApi : IPaymentApi
{
    private readonly TourOfferingService _tourOfferingService;
    private readonly TourOfferingQueries _tourOfferingQueries;
    private readonly IProductReadRepository _productReadRepository;
    private readonly ITourPurchaseTokenRepository _purchaseTokens;
    private readonly TourTrialQueries _tourTrialQueries;

    public PaymentApi(
        TourOfferingService tourOfferingService,
        TourOfferingQueries tourOfferingQueries,
        IProductReadRepository productReadRepository,
        ITourPurchaseTokenRepository purchaseTokens,
        TourTrialQueries tourTrialQueries)
    {
        _tourOfferingService = tourOfferingService;
        _tourOfferingQueries = tourOfferingQueries;
        _productReadRepository = productReadRepository;
        _purchaseTokens = purchaseTokens;
        _tourTrialQueries = tourTrialQueries;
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
}
