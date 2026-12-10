namespace Payment.Application.TrialAnalytics;

public sealed record TourTrialAnalyticsDto(Guid TourId, string Name, TrialConversionDto Conversion);
