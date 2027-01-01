namespace Payment.Application.EarningsAnalytics;

// ConversionRate is from 0 to 1 and null when no trial has ended yet;
// AverageHoursToPurchase is null when no trial was converted.
public sealed record TrialConversionDto(
    int Started,
    int Converted,
    int Expired,
    int Active,
    double? ConversionRate,
    double? AverageHoursToPurchase);
