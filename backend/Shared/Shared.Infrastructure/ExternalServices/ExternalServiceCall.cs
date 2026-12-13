using System.Text.Json;
using Polly.CircuitBreaker;
using Polly.RateLimiting;
using Polly.Timeout;

namespace Shared.Infrastructure.ExternalServices;

/// <summary>
/// The one way an adapter calls its service. It sends the request through the service's
/// protected <see cref="HttpClient"/> and turns every way the service can fail into an outcome,
/// so the adapter's caller never sees an exception from the service.
/// </summary>
public static class ExternalServiceCall
{
    // read turns the service's answer into success or no result; a failed status it does not
    // recognise is left to EnsureSuccessStatusCode, which ends as unavailable here.
    public static async Task<ExternalServiceResult<T>> GetAsync<T>(
        HttpClient http, string address, Func<HttpResponseMessage, Task<ExternalServiceResult<T>>> read)
        where T : class
    {
        try
        {
            using var response = await http.GetAsync(address);
            return await read(response);
        }
        catch (ExternalServiceNotConfiguredException)
        {
            return ExternalServiceResult<T>.Unavailable(ExternalServiceUnavailableReason.NotConfigured);
        }
        catch (DailyQuotaExhaustedException)
        {
            return ExternalServiceResult<T>.Unavailable(ExternalServiceUnavailableReason.QuotaExhausted);
        }
        catch (Exception exception) when (IsServiceFailure(exception))
        {
            return ExternalServiceResult<T>.Unavailable(ExternalServiceUnavailableReason.Unavailable);
        }
    }

    private static bool IsServiceFailure(Exception exception)
    {
        return exception is HttpRequestException      // network error or a failed status
            or TimeoutRejectedException                // attempt or total timeout
            or BrokenCircuitException                  // circuit open
            or RateLimiterRejectedException            // the waiting queue is full
            or JsonException                           // an answer that is not what the service promises
            or TaskCanceledException { InnerException: TimeoutException }; // HttpClient's timeout, e.g. a stalled body
    }
}
