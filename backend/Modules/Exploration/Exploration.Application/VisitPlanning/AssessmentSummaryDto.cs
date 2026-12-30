namespace Exploration.Application.VisitPlanning;

public sealed record AssessmentSummaryDto(
    double LowestTemperatureCelsius,
    double HighestTemperatureCelsius,
    double TotalPrecipitationMillimetres,
    double StrongestWindKilometresPerHour);
