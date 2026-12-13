using Exploration.Application.Tours;
using Exploration.Domain.Tours;
using Payment.Contracts;
using Shared.Domain.Exceptions;

namespace Exploration.Application.TourAuthoring;

public sealed class TourAuthoringQueries
{
    private readonly ITourReadRepository _tourReadRepository;
    private readonly ITourRepository _tourRepository;
    private readonly IPaymentApi _paymentApi;

    public TourAuthoringQueries(ITourReadRepository tourReadRepository, ITourRepository tourRepository, IPaymentApi paymentApi)
    {
        _tourReadRepository = tourReadRepository;
        _tourRepository = tourRepository;
        _paymentApi = paymentApi;
    }

    public Task<List<TourDto>> GetByAuthorAsync(Guid authorId)
    {
        return _tourReadRepository.GetByAuthorAsync(authorId);
    }

    public async Task<TourKeyPointsDto> GetKeyPointsAsync(Guid tourId, Guid authorId)
    {
        var keyPoints = await _tourReadRepository.GetKeyPointsAsync(tourId, authorId);
        var tour = await _tourRepository.GetByIdAsync(tourId);
        if (keyPoints is null || tour is null)
        {
            throw new NotFoundException($"Tour {tourId} does not exist.");
        }

        var distances = tour.DistancesToNextKeyPoint();
        var prices = await _paymentApi.GetPricesByTourIdsAsync([tourId]);
        var freeKeyPoints = await _paymentApi.GetTrialFreePartsAsync(tourId);
        return keyPoints with
        {
            KeyPoints = keyPoints.KeyPoints
                .Select(keyPoint => keyPoint with { DistanceToNextInMetres = distances[keyPoint.Id] })
                .ToList(),
            PriceInEc = prices.TryGetValue(tourId, out var price) ? price : null,
            FreeKeyPoints = freeKeyPoints
        };
    }
}
