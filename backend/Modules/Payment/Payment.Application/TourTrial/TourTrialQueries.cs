using Payment.Application.Products;
using Payment.Application.ShoppingCart;
using Payment.Application.Subscriptions;
using Payment.Application.Trials;
using Payment.Contracts;
using Shared.Domain.Exceptions;

namespace Payment.Application.TourTrial;

public sealed class TourTrialQueries
{
    private readonly IProductReadRepository _productReadRepository;
    private readonly IProductRepository _products;
    private readonly ITourPurchaseTokenRepository _purchases;
    private readonly ITrialRepository _trials;
    private readonly ISubscriptionRepository _subscriptions;

    public TourTrialQueries(
        IProductReadRepository productReadRepository,
        IProductRepository products,
        ITourPurchaseTokenRepository purchases,
        ITrialRepository trials,
        ISubscriptionRepository subscriptions)
    {
        _productReadRepository = productReadRepository;
        _products = products;
        _purchases = purchases;
        _trials = trials;
        _subscriptions = subscriptions;
    }

    // Only the offer: whether the buyer may start the trial is decided by the command.
    public async Task<TrialOfferDto> GetTrialOfferAsync(Guid tourId)
    {
        return await _productReadRepository.GetTrialOfferAsync(tourId)
            ?? throw new NotFoundException("The tour offers no trial.");
    }

    // Subscription P10, P11: Epic opens every tour while it is valid, and access ends as soon as it is not.
    public async Task<BuyerTourAccess> GetTourAccessAsync(Guid buyerId, Guid tourId)
    {
        var now = DateTime.UtcNow;
        if (await _purchases.ExistsAsync(buyerId, tourId))
        {
            return BuyerTourAccess.Full();
        }

        var subscription = await _subscriptions.GetByBuyerIdAsync(buyerId);
        if (subscription is not null && subscription.OpensAllToursAt(now))
        {
            return BuyerTourAccess.Full();
        }

        var trial = await _trials.GetAsync(buyerId, tourId);
        return trial is not null && trial.IsActiveAt(now)
            ? BuyerTourAccess.Trial(trial.FreeParts)
            : BuyerTourAccess.None();
    }

    public async Task<TrialStatus> GetTrialStatusAsync(Guid buyerId, Guid tourId)
    {
        // The author and a buyer who owns the tour get neither the offer nor their old trial.
        var product = await _products.GetByTourIdAsync(tourId);
        if (product is null || product.AuthorId == buyerId || await _purchases.ExistsAsync(buyerId, tourId))
        {
            return new TrialStatus(null, TrialState.None, null);
        }

        var offeredFreeParts = product.TrialOffer?.FreeParts;
        var trial = await _trials.GetAsync(buyerId, tourId);
        if (trial is null)
        {
            return new TrialStatus(offeredFreeParts, TrialState.None, null);
        }

        var state = trial.IsActiveAt(DateTime.UtcNow) ? TrialState.Active : TrialState.Expired;
        return new TrialStatus(offeredFreeParts, state, trial.ExpiresAt);
    }
}
