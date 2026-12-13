using Exploration.Application.TourExecutions;
using Exploration.Application.Tours;
using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using Maps.Contracts;
using Payment.Contracts;
using Shared.Domain.Exceptions;

namespace Exploration.Application.TourExecuting;

public sealed class TourExecutingService
{
    private readonly ITourExecutionRepository _tourExecutionRepository;
    private readonly ITourRepository _tourRepository;
    private readonly TourStart _tourStart;
    private readonly TourProgress _tourProgress;
    private readonly IPaymentApi _paymentApi;
    private readonly IMapsApi _mapsApi;
    private readonly IUnitOfWork _unitOfWork;

    public TourExecutingService(
        ITourExecutionRepository tourExecutionRepository,
        ITourRepository tourRepository,
        TourStart tourStart,
        TourProgress tourProgress,
        IPaymentApi paymentApi,
        IMapsApi mapsApi,
        IUnitOfWork unitOfWork)
    {
        _tourExecutionRepository = tourExecutionRepository;
        _tourRepository = tourRepository;
        _tourStart = tourStart;
        _tourProgress = tourProgress;
        _paymentApi = paymentApi;
        _mapsApi = mapsApi;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> StartAsync(Guid touristId, Guid tourId)
    {
        if (await _tourRepository.GetByIdAsync(tourId) is null)
        {
            throw new NotFoundException("Tour is unavailable.");
        }
        var access = await GetAccessAsync(touristId, tourId);
        var position = await GetPositionAsync(touristId);
        var activeExecution = await _tourExecutionRepository.GetActiveAsync(touristId);

        var execution = _tourStart.Start(touristId, tourId, position, activeExecution, access);
        _tourExecutionRepository.Add(execution);
        await _unitOfWork.SaveChangesAsync();

        return execution.Id;
    }

    public async Task AbandonAsync(Guid touristId)
    {
        var execution = await _tourExecutionRepository.GetActiveAsync(touristId)
            ?? throw new NotFoundException("You have no active tour.");

        execution.Abandon();
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task CheckAsync(Guid touristId)
    {
        var position = await GetPositionAsync(touristId);
        var execution = await _tourExecutionRepository.GetActiveAsync(touristId)
            ?? throw new NotFoundException("You have no active tour.");
        var tour = await _tourRepository.GetByIdAsync(execution.TourId)
            ?? throw new NotFoundException("Tour is unavailable.");
        var access = await GetAccessAsync(touristId, tour.Id);

        _tourProgress.Check(execution, tour, position, access);
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<TourAccess> GetAccessAsync(Guid touristId, Guid tourId)
    {
        return TourAccessTranslation.ToTourAccess(await _paymentApi.GetTourAccessAsync(touristId, tourId));
    }

    private async Task<GeoLocation> GetPositionAsync(Guid touristId)
    {
        var position = await _mapsApi.GetCurrentPositionAsync(touristId);
        if (position is null)
        {
            throw new DomainException("Set your position on the map first.");
        }
        return new GeoLocation(position.Latitude, position.Longitude);
    }
}
