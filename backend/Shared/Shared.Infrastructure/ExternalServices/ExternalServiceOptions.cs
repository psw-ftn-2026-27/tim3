namespace Shared.Infrastructure.ExternalServices;

/// <summary>
/// Settings of one external service, bound from <c>ExternalServices:&lt;Name&gt;</c>. Everything
/// except the key lives in <c>Host.Api/appsettings.json</c>; the key comes from user-secrets or
/// the environment variable <c>ExternalServices__&lt;Name&gt;__ApiKey</c> and is never written
/// to a log, an exception message, or <see cref="ToString"/>. The protection settings are grouped
/// the same way in the configuration file: Timeouts, Limits, Retry, and CircuitBreaker.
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

    public ExternalServiceTimeouts Timeouts { get; set; } = new();

    public ExternalServiceLimits Limits { get; set; } = new();

    public ExternalServiceRetry Retry { get; set; } = new();

    public ExternalServiceCircuitBreaker CircuitBreaker { get; set; } = new();

    public bool IsConfigured =>
        Authentication == ExternalServiceAuthentication.None || !string.IsNullOrWhiteSpace(ApiKey);

    public override string ToString()
    {
        return $"{BaseUrl} (authentication {Authentication}, key {(string.IsNullOrWhiteSpace(ApiKey) ? "not set" : "set")})";
    }
}

public sealed class ExternalServiceTimeouts
{
    // How long one attempt may take.
    public TimeSpan Attempt { get; set; }

    // How long the whole call may take, with every retry, every wait in the queue, and reading
    // the answer's body.
    public TimeSpan Total { get; set; }
}

public sealed class ExternalServiceLimits
{
    public int RequestsPerSecond { get; set; }

    // How many requests may wait for their turn; one more is refused as unavailable.
    public int QueueLimit { get; set; }

    // Requests allowed per UTC day; no value means no daily limit.
    public int? DailyQuota { get; set; }
}

public sealed class ExternalServiceRetry
{
    // How many times a failed attempt is repeated; 0 turns retries off, for a service where a
    // repeated request costs too much.
    public int Count { get; set; }

    // Wait before the first retry; every next retry waits about twice as long.
    public TimeSpan BaseDelay { get; set; }
}

public sealed class ExternalServiceCircuitBreaker
{
    // The circuit opens when at least this many attempts were made within SamplingDuration and
    // every one of them failed; a single success in that window keeps it closed. It is not a
    // count of failures in a row.
    public int Failures { get; set; }

    public TimeSpan SamplingDuration { get; set; }

    // How long the service is not called once the circuit is open.
    public TimeSpan BreakDuration { get; set; }
}
