namespace Shared.Infrastructure.ExternalServices;

/// <summary>
/// How one call to an external service ended: a value, no result (the service answered that
/// there is nothing), or unavailable with a reason. Adapters return it instead of null or an
/// exception, so the caller decides what each outcome means for its use case.
/// </summary>
public sealed record ExternalServiceResult<T>
    where T : class
{
    private ExternalServiceResult(ExternalServiceOutcome outcome, T? value, ExternalServiceUnavailableReason? reason)
    {
        Outcome = outcome;
        Value = value;
        Reason = reason;
    }

    public ExternalServiceOutcome Outcome { get; }

    // Set only on success.
    public T? Value { get; }

    // Set only when the service is unavailable.
    public ExternalServiceUnavailableReason? Reason { get; }

    public static ExternalServiceResult<T> Success(T value)
    {
        return new ExternalServiceResult<T>(ExternalServiceOutcome.Success, value, null);
    }

    public static ExternalServiceResult<T> NoResult()
    {
        return new ExternalServiceResult<T>(ExternalServiceOutcome.NoResult, null, null);
    }

    public static ExternalServiceResult<T> Unavailable(ExternalServiceUnavailableReason reason)
    {
        return new ExternalServiceResult<T>(ExternalServiceOutcome.Unavailable, null, reason);
    }
}
