using Exploration.Domain.Tours;
using Weather.Contracts;

namespace Exploration.Application.VisitPlanning;

// The assessment comes from the domain, and the source and the refresh time from Weather's answer,
// because the domain does not know them. Times are sent as the local time of the tour's place.
public static class SlotAssessmentTranslation
{
    public static SlotAssessmentDto ToDto(SlotAssessment assessment, PackingList packingList, Forecast forecast)
    {
        return new SlotAssessmentDto(
            assessment.Rating,
            assessment.Reasons().Select(ToDto).ToList(),
            ToSummaryDto(assessment),
            packingList.Items.Select(ToDto).ToList(),
            assessment.Hours.Select(ToDto).ToList(),
            forecast.Source,
            forecast.RetrievedAt);
    }

    private static AssessmentReasonDto ToDto(AssessmentReason reason)
    {
        return new AssessmentReasonDto(reason.Kind, reason.Period.From.DateTime, reason.Period.To.DateTime);
    }

    private static AssessmentSummaryDto ToSummaryDto(SlotAssessment assessment)
    {
        return new AssessmentSummaryDto(
            assessment.LowestTemperatureCelsius,
            assessment.HighestTemperatureCelsius,
            assessment.TotalPrecipitationMillimetres,
            assessment.StrongestWindKilometresPerHour);
    }

    private static PackingItemDto ToDto(PackingItem item)
    {
        return new PackingItemDto(item.Kind, item.Reasons.Select(ToDto).ToList());
    }

    private static PackingReasonDto ToDto(PackingReason reason)
    {
        return new PackingReasonDto(reason.Kind, reason.Period?.From.DateTime, reason.Period?.To.DateTime);
    }

    private static HourWeatherDto ToDto(HourWeather hour)
    {
        return new HourWeatherDto(hour.Time.DateTime, hour.TemperatureCelsius, hour.PrecipitationMillimetres,
            hour.WindSpeedKilometresPerHour, hour.State);
    }
}
