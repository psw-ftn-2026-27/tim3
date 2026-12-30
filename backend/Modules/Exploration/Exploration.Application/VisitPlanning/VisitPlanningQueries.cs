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

    // Anyone gets an assessment for a published tour, and a buyer for any other; the author has no
    // special access. Payment is asked last, only when the tour is not published. The answer never
    // tells the name or the location of the first key point, because it may be hidden before purchase.
    public async Task<AssessmentResultDto> GetSlotAssessmentAsync(Guid userId, Guid tourId, VisitSlotInputDto dto)
    {
        var tour = await _tourRepository.GetByIdAsync(tourId);
        var isVisible = tour is not null
            && (tour.Status == TourStatus.Published || await _paymentApi.OwnsTourAsync(userId, tourId));
        if (!isVisible)
        {
            throw new NotFoundException($"Tour {tourId} does not exist.");
        }

        var slot = tour!.PlanVisit(dto.Transport, dto.Departure);
        var start = tour.StartLocation();
        var lookup = await _weatherApi.FindForecastAsync(start.Latitude, start.Longitude);
        if (lookup.Forecast is null)
        {
            throw new ServiceUnavailableException("The weather forecast is currently unavailable.");
        }

        var result = slot.Assess(ForecastTranslation.ToHourWeather(lookup.Forecast), DateTimeOffset.UtcNow);
        return new AssessmentResultDto(
            result.Status,
            result.Assessment is null
                ? null
                : ToDto(result.Assessment, tour.PlanPacking(dto.Transport, result.Assessment), lookup.Forecast));
    }

    private static SlotAssessmentDto ToDto(SlotAssessment assessment, PackingList packingList, Forecast forecast)
    {
        return new SlotAssessmentDto(
            assessment.Rating,
            assessment.Reasons()
                .Select(reason => new AssessmentReasonDto(reason.Kind, reason.Period.From.DateTime, reason.Period.To.DateTime))
                .ToList(),
            new AssessmentSummaryDto(
                assessment.LowestTemperatureCelsius,
                assessment.HighestTemperatureCelsius,
                assessment.TotalPrecipitationMillimetres,
                assessment.StrongestWindKilometresPerHour),
            packingList.Items
                .Select(item => new PackingItemDto(item.Kind, item.Reasons
                    .Select(reason => new PackingReasonDto(reason.Kind, reason.Period?.From.DateTime, reason.Period?.To.DateTime))
                    .ToList()))
                .ToList(),
            assessment.Hours
                .Select(hour => new HourWeatherDto(hour.Time.DateTime, hour.TemperatureCelsius,
                    hour.PrecipitationMillimetres, hour.WindSpeedKilometresPerHour, hour.State))
                .ToList(),
            forecast.Source,
            forecast.RetrievedAt);
    }
}
