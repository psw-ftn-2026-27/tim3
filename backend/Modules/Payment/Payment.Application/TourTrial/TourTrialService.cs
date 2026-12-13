using Payment.Application.Products;
using Payment.Application.ShoppingCart;
using Payment.Application.Trials;
using Payment.Domain.Trials;
using Shared.Domain.Exceptions;

namespace Payment.Application.TourTrial;

public sealed class TourTrialService
{
    private readonly IProductRepository _products;
    private readonly ITourPurchaseTokenRepository _purchases;
    private readonly ITrialRepository _trials;
    private readonly ITourAvailability _availability;
    private readonly TrialStart _trialStart;
    private readonly IUnitOfWork _unitOfWork;

    public TourTrialService(
        IProductRepository products,
        ITourPurchaseTokenRepository purchases,
        ITrialRepository trials,
        ITourAvailability availability,
        TrialStart trialStart,
        IUnitOfWork unitOfWork)
    {
        _products = products;
        _purchases = purchases;
        _trials = trials;
        _availability = availability;
        _trialStart = trialStart;
        _unitOfWork = unitOfWork;
    }

    public async Task StartTrialAsync(Guid buyerId, Guid tourId)
    {
        var product = await _products.GetByTourIdAsync(tourId)
            ?? throw new NotFoundException("The tour has no product on offer.");
        var ownsTour = await _purchases.ExistsAsync(buyerId, tourId);
        var existingTrial = await _trials.GetAsync(buyerId, tourId);
        var tourAvailable = await _availability.IsAvailableAsync(tourId);

        var trial = _trialStart.Start(buyerId, product, tourAvailable, ownsTour, existingTrial, DateTime.UtcNow);
        _trials.Add(trial);
        await _unitOfWork.SaveChangesAsync();
    }
}
