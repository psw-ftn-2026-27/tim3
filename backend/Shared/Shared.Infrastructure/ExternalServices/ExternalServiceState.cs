using Polly.CircuitBreaker;

namespace Shared.Infrastructure.ExternalServices;

/// <summary>
/// Everything one service shares across all its calls, held once per service as a singleton:
/// its settings, its rate limiter, its daily quota, and a view of its circuit breaker. The
/// health check reads the status from here, so it never has to call the service.
/// </summary>
public sealed class ExternalServiceState
{
    private readonly TimeProvider _time;
    private readonly object _lock = new();
    private DateTimeOffset _breakEndsAt;

    internal ExternalServiceState(string name, ExternalServiceOptions options, TimeProvider time)
    {
        _time = time;
        Name = name;
        Options = options;
        RateLimiter = new ExternalServiceRateLimiter(options.Limits.RequestsPerSecond, options.Limits.QueueLimit, time);
        Quota = new DailyQuota(options.Limits.DailyQuota, time);
        CircuitBreaker = new CircuitBreakerStateProvider();
    }

    public string Name { get; }

    internal ExternalServiceOptions Options { get; }

    internal ExternalServiceRateLimiter RateLimiter { get; }

    internal DailyQuota Quota { get; }

    internal CircuitBreakerStateProvider CircuitBreaker { get; }

    // True while the circuit is open and its break is not over, so a call would be refused
    // anyway. The circuit breaker's own state cannot tell this: it stays "open" after the
    // break until a call reaches the breaker, so the pipeline must not refuse on that state.
    internal bool IsInBreak
    {
        get
        {
            lock (_lock)
            {
                return _time.GetUtcNow() < _breakEndsAt;
            }
        }
    }

    // Called by the circuit breaker each time it opens, including after a failed trial call.
    internal void CircuitOpenedFor(TimeSpan breakDuration)
    {
        lock (_lock)
        {
            _breakEndsAt = _time.GetUtcNow() + breakDuration;
        }
    }

    public ExternalServiceStatus GetStatus()
    {
        return new ExternalServiceStatus(
            Name,
            Options.IsConfigured,
            CircuitBreaker.CircuitState != CircuitState.Closed,
            Quota.IsExhausted);
    }
}
