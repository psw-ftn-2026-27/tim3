using Exploration.Domain.Tours;

namespace Exploration.Application.VisitPlanning;

// Source and RetrievedAt (in UTC) describe the forecast the assessment comes from.
public sealed record SlotAssessmentDto(
    SlotRating Rating,
    List<AssessmentReasonDto> Reasons,
    AssessmentSummaryDto Summary,
    List<HourWeatherDto> Hours,
    string Source,
    DateTimeOffset RetrievedAt);
