using System.Threading.RateLimiting;
using Microsoft.Extensions.Http.Resilience;
using Polly;
using Polly.CircuitBreaker;
using Polly.RateLimiting;

namespace Shared.Infrastructure.ExternalServices;

// The resilience pipeline of one service, from the outside in:
//   total timeout -> retry -> rate limiter -> circuit breaker -> attempt timeout.
// The rate limiter sits inside the retry, so a retried attempt also waits for its turn.
// Before an attempt takes a turn, it is refused at once when the circuit is open and its break
// is not over, or when today's quota is spent: such an attempt would be refused after its
// turn anyway, and waiting would only delay it and the requests behind it, or, once the queue
// is full, refuse it for the wrong reason. The circuit breaker and the quota handler stay
// where they are, so the breaker still counts only attempts that reached the service, and the
// quota is still taken by each attempt right before the network.
internal static class ExternalServicePipeline
{
    // The circuit opens only when every attempt in the sampling window failed, and there were
    // at least CircuitBreaker:Failures of them.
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
            .AddRateLimiter(new RateLimiterStrategyOptions { RateLimiter = arguments => TakeTurnAsync(state, arguments) })
            .AddCircuitBreaker(CircuitBreaker(options.CircuitBreaker, state))
            .AddTimeout(options.Timeouts.Attempt);
    }

    // Refuses an attempt the service would refuse anyway, before it waits in the queue;
    // otherwise waits for the attempt's turn.
    private static ValueTask<RateLimitLease> TakeTurnAsync(ExternalServiceState state, RateLimiterArguments arguments)
    {
        if (state.IsInBreak)
        {
            throw new BrokenCircuitException();
        }
        if (state.Quota.IsExhausted)
        {
            throw new DailyQuotaExhaustedException();
        }

        // The pipeline's token, so the total timeout can end the wait (backend/AGENTS.md, Conventions).
        return state.RateLimiter.AcquireAsync(1, arguments.Context.CancellationToken);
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
            OnOpened = arguments =>
            {
                state.CircuitOpenedFor(arguments.BreakDuration);
                return default;
            },
        };
    }
}
