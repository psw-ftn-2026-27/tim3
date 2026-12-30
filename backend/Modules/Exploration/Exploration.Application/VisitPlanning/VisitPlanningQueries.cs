using Exploration.Application.Tours;
using Exploration.Domain.Tours;
using Payment.Contracts;
using Shared.Domain.Exceptions;
using Weather.Contracts;

namespace Exploration.Application.VisitPlanning;

public sealed class VisitPlanningQueries
{
    private readonly ITourRepository _tourRepository;
    private readonly IPaymentApi _paymentApi;
    private readonly IWeatherApi _weatherApi;

    public VisitPlanningQueries(ITourRepository tourRepository, IPaymentApi paymentApi, IWeatherApi weatherApi)
    {
        _tourRepository = tourRepository;
        _paymentApi = paymentApi;
        _weatherApi = weatherApi;
    }

    // The answer never tells the name or the location of the first key point, because it may be hidden
    // before purchase.
    public async Task<AssessmentResultDto> GetSlotAssessmentAsync(Guid userId, Guid tourId, VisitSlotInputDto dto)
    {
        var tour = await GetVisibleTourAsync(userId, tourId);
        var slot = tour.PlanVisit(dto.Transport, dto.Departure);
        var forecast = await GetForecastAsync(tour);

        var result = slot.Assess(ForecastTranslation.ToHourWeather(forecast), DateTimeOffset.UtcNow);
        return new AssessmentResultDto(
            result.Status,
            result.Assessment is null
                ? null
                : SlotAssessmentTranslation.ToDto(
                    result.Assessment, tour.PlanPacking(dto.Transport, result.Assessment), forecast));
    }

    // Anyone may plan a visit to a published tour, and a buyer to any other; the author has no special
    // access. Payment is asked last, only when the tour is not published.
    private async Task<Tour> GetVisibleTourAsync(Guid userId, Guid tourId)
    {
        var tour = await _tourRepository.GetByIdAsync(tourId);
        var isVisible = tour is not null
            && (tour.Status == TourStatus.Published || await _paymentApi.OwnsTourAsync(userId, tourId));
        if (!isVisible)
        {
            throw new NotFoundException($"Tour {tourId} does not exist.");
        }
        return tour!;
    }

    private async Task<Forecast> GetForecastAsync(Tour tour)
    {
        var start = tour.StartLocation();
        var lookup = await _weatherApi.FindForecastAsync(start.Latitude, start.Longitude);
        return lookup.Forecast
            ?? throw new ServiceUnavailableException("The weather forecast is currently unavailable.");
    }
}
