using Polly.CircuitBreaker;

namespace Shared.Infrastructure.ExternalServices;

/// <summary>
/// Everything one service shares across all its calls, held once per service as a singleton:
/// its settings, its rate limiter, its daily quota, and a view of its circuit breaker. The
/// health check reads the status from here, so it never has to call the service.
/// </summary>
public sealed class ExternalServiceState
{
    internal ExternalServiceState(string name, ExternalServiceOptions options, TimeProvider time)
    {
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

    public ExternalServiceStatus GetStatus()
    {
        return new ExternalServiceStatus(
            Name,
            Options.IsConfigured,
            CircuitBreaker.CircuitState != CircuitState.Closed,
            Quota.IsExhausted);
    }
}
