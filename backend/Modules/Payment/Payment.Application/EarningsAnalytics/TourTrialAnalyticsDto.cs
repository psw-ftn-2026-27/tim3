namespace Payment.Application.EarningsAnalytics;

public sealed record TourTrialAnalyticsDto(Guid TourId, string Name, TrialConversionDto Conversion);
