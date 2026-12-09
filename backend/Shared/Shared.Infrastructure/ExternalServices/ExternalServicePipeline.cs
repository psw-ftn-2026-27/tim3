using Microsoft.Extensions.Http.Resilience;
using Polly;

namespace Shared.Infrastructure.ExternalServices;

// The resilience pipeline of one service, from the outside in:
//   total timeout -> retry -> rate limiter -> circuit breaker -> attempt timeout.
// The rate limiter sits inside the retry, so a retried attempt also waits for its turn.
internal static class ExternalServicePipeline
{
    // The circuit opens only when every attempt in the sampling window failed, which with a
    // minimum number of attempts means that many failures in a row.
    private const double AllAttemptsFailed = 1.0;

    public static void Configure(
        ResiliencePipelineBuilder<HttpResponseMessage> pipeline, ExternalServiceState state, TimeProvider time)
    {
        var options = state.Options;
        pipeline.TimeProvider = time;

        pipeline.AddTimeout(options.Timeouts.Total);
        // With Retry:Count 0 the service is never asked twice; the library itself does not
        // accept a retry strategy with zero retries, so the strategy is left out.
        if (options.Retry.Count > 0)
        {
            pipeline.AddRetry(Retry(options.Retry));
        }
        pipeline
            .AddRateLimiter(state.RateLimiter)
            .AddCircuitBreaker(CircuitBreaker(options.CircuitBreaker, state))
            .AddTimeout(options.Timeouts.Attempt);
    }

    private static HttpRetryStrategyOptions Retry(ExternalServiceRetry settings)
    {
        // The default predicate retries only transient failures: a network error, a timeout,
        // 5xx, 408 and 429. Any other 4xx is never retried.
        var retry = new HttpRetryStrategyOptions
        {
            MaxRetryAttempts = settings.Count,
            Delay = settings.BaseDelay,
            BackoffType = DelayBackoffType.Exponential,
            UseJitter = true,
            ShouldRetryAfterHeader = true,
        };
        // Only idempotent requests (GET and the like) are retried.
        retry.DisableForUnsafeHttpMethods();
        return retry;
    }

    private static HttpCircuitBreakerStrategyOptions CircuitBreaker(ExternalServiceCircuitBreaker settings, ExternalServiceState state)
    {
        return new HttpCircuitBreakerStrategyOptions
        {
            FailureRatio = AllAttemptsFailed,
            MinimumThroughput = settings.Failures,
            SamplingDuration = settings.SamplingDuration,
            BreakDuration = settings.BreakDuration,
            StateProvider = state.CircuitBreaker,
        };
    }
}
