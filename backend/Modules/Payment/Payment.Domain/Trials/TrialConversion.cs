namespace Payment.Domain.Trials;

// The conversion of a group of trials into purchases. ConversionRate is null when no trial has ended,
// and AverageTimeToPurchase is null when no trial was converted.
public sealed record TrialConversion(
    int Started,
    int Converted,
    int Expired,
    int Active,
    double? ConversionRate,
    TimeSpan? AverageTimeToPurchase);
