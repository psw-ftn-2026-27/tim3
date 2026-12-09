namespace Shared.Infrastructure.ExternalServices;

/// <summary>
/// Settings of one external service, bound from <c>ExternalServices:&lt;Name&gt;</c>. Everything
/// except the key lives in <c>Host.Api/appsettings.json</c>; the key comes from user-secrets or
/// the environment variable <c>ExternalServices__&lt;Name&gt;__ApiKey</c> and is never written
/// to a log, an exception message, or <see cref="ToString"/>.
/// </summary>
public sealed class ExternalServiceOptions
{
    public string BaseUrl { get; set; } = "";

    public string UserAgent { get; set; } = "";

    public ExternalServiceAuthentication Authentication { get; set; }

    // Name of the header or query parameter that carries the key.
    public string KeyName { get; set; } = "";

    public string ApiKey { get; set; } = "";

    // A required service without a key stops the server at startup; an optional one only
    // answers "not configured".
    public bool Required { get; set; }

    // How long one attempt may take.
    public TimeSpan AttemptTimeout { get; set; }

    // How long the whole call may take, with every retry and every wait in the queue.
    public TimeSpan TotalTimeout { get; set; }

    public int RequestsPerSecond { get; set; }

    // How many requests may wait for their turn; one more is refused as unavailable.
    public int QueueLimit { get; set; }

    // Requests allowed per UTC day; no value means no daily limit.
    public int? DailyQuota { get; set; }

    public int RetryCount { get; set; }

    // Wait before the first retry; every next retry waits about twice as long.
    public TimeSpan RetryBaseDelay { get; set; }

    // The circuit opens when this many attempts within the sampling duration all failed.
    public int CircuitBreakerFailures { get; set; }

    public TimeSpan CircuitBreakerSamplingDuration { get; set; }

    // How long the service is not called once the circuit is open.
    public TimeSpan CircuitBreakerBreakDuration { get; set; }

    public bool IsConfigured =>
        Authentication == ExternalServiceAuthentication.None || !string.IsNullOrWhiteSpace(ApiKey);

    public override string ToString()
    {
        return $"{BaseUrl} (authentication {Authentication}, key {(string.IsNullOrWhiteSpace(ApiKey) ? "not set" : "set")})";
    }
}
