namespace Exploration.Domain.Tours;

// Why a slot is not favourable, and the uninterrupted period in which that holds.
public sealed record AssessmentReason
{
    public AssessmentReasonKind Kind { get; }
    public WeatherPeriod Period { get; }

    public AssessmentReason(AssessmentReasonKind kind, WeatherPeriod period)
    {
        Kind = kind;
        Period = period;
    }
}
