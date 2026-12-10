using Exploration.Application.TourExecutions;
using Payment.Contracts;
using Shared.Domain.Exceptions;

namespace Exploration.Application.TourExecuting;

public sealed class TourExecutingQueries
{
    private readonly ITourExecutionReadRepository _tourExecutionReadRepository;
    private readonly IPaymentApi _paymentApi;

    public TourExecutingQueries(ITourExecutionReadRepository tourExecutionReadRepository, IPaymentApi paymentApi)
    {
        _tourExecutionReadRepository = tourExecutionReadRepository;
        _paymentApi = paymentApi;
    }

    // Key points are reached strictly in the tour's order, so the next one is the one right after
    // the reached ones.
    public async Task<ActiveTourDto> GetActiveAsync(Guid touristId)
    {
        var activeTour = await _tourExecutionReadRepository.GetActiveAsync(touristId)
            ?? throw new NotFoundException("You have no active tour.");
        var access = TourAccessTranslation.ToTourAccess(
            await _paymentApi.GetTourAccessAsync(touristId, activeTour.TourId));
        activeTour = activeTour with { IsPurchased = access.IsFull };
        if (activeTour.NextKeyPoint is null)
        {
            return activeTour;
        }

        var isLocked = !access.Covers(activeTour.ReachedKeyPoints.Count + 1);
        return activeTour with { NextKeyPoint = activeTour.NextKeyPoint with { IsLocked = isLocked } };
    }

    public async Task<TourExecutionDto> GetByIdAsync(Guid touristId, Guid executionId)
    {
        return await _tourExecutionReadRepository.GetByIdAsync(touristId, executionId)
            ?? throw new NotFoundException("Tour execution is unavailable.");
    }
}
