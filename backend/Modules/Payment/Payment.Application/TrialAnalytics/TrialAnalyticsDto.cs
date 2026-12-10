namespace Payment.Application.TrialAnalytics;

// Overall is computed over all the trials of the author's tours together, not as an average of the tour rows.
public sealed record TrialAnalyticsDto(TrialConversionDto Overall, List<TourTrialAnalyticsDto> Tours);
