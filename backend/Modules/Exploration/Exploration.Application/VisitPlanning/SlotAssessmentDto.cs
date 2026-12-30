using Exploration.Domain.Tours;

namespace Exploration.Application.VisitPlanning;

// PackingItems is empty when nothing special is needed. Source and RetrievedAt (in UTC) describe
// the forecast the assessment comes from.
public sealed record SlotAssessmentDto(
    SlotRating Rating,
    List<AssessmentReasonDto> Reasons,
    AssessmentSummaryDto Summary,
    List<PackingItemDto> PackingItems,
    List<HourWeatherDto> Hours,
    string Source,
    DateTimeOffset RetrievedAt);
