using Microsoft.Extensions.Options;

namespace Shared.Infrastructure.ExternalServices;

// Checks one service's settings when the server starts, so a wrong value stops startup instead
// of the first call. Messages name the service and the setting, never the key's value.
internal sealed class ExternalServiceOptionsValidator : IValidateOptions<ExternalServiceOptions>
{
    // Bounds the resilience library (Polly) itself enforces. A value outside them would pass a
    // weaker check here and then fail on the first call instead of at startup.
    private const int MinimumCircuitBreakerFailures = 2;
    private static readonly TimeSpan MinimumTimeout = TimeSpan.FromMilliseconds(10);
    private static readonly TimeSpan MinimumCircuitBreakerDuration = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan MaximumDuration = TimeSpan.FromDays(1);

    private readonly string _name;

    public ExternalServiceOptionsValidator(string name)
    {
        _name = name;
    }

    public ValidateOptionsResult Validate(string? name, ExternalServiceOptions options)
    {
        if (name != _name)
        {
            return ValidateOptionsResult.Skip;
        }

        var failures = new List<string>();
        ValidateConnection(options, failures);
        ValidateLimits(options.Limits, failures);
        ValidateResilience(options, failures);

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures.Select(failure => $"External service {_name}: {failure}"));
    }

    // Where the service is and how the application introduces itself and its key.
    private void ValidateConnection(ExternalServiceOptions options, List<string> failures)
    {
        if (!Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out _))
        {
            failures.Add("BaseUrl must be an absolute address.");
        }
        if (string.IsNullOrWhiteSpace(options.UserAgent))
        {
            failures.Add("UserAgent must name the application.");
        }
        if (options.Authentication != ExternalServiceAuthentication.None && string.IsNullOrWhiteSpace(options.KeyName))
        {
            failures.Add("KeyName must name the header or query parameter that carries the key.");
        }
        if (options.Required && !options.IsConfigured)
        {
            failures.Add($"the service is required but has no API key; set it in user-secrets or in the environment variable ExternalServices__{_name}__ApiKey.");
        }
    }

    // How many requests may leave, wait, and be spent in a day.
    private static void ValidateLimits(ExternalServiceLimits limits, List<string> failures)
    {
        if (limits.RequestsPerSecond <= 0)
        {
            failures.Add("Limits:RequestsPerSecond must be positive.");
        }
        if (limits.QueueLimit <= 0)
        {
            failures.Add("Limits:QueueLimit must be positive, so requests over the limit wait instead of failing.");
        }
        if (limits.DailyQuota <= 0)
        {
            failures.Add("Limits:DailyQuota must be positive when it is set.");
        }
    }

    // How long a call may take, how it is repeated, and when the service is left alone.
    private static void ValidateResilience(ExternalServiceOptions options, List<string> failures)
    {
        // Timeouts:Attempt has no upper bound of its own: it is at most Timeouts:Total.
        if (options.Timeouts.Attempt < MinimumTimeout)
        {
            failures.Add($"Timeouts:Attempt must be at least {MinimumTimeout}.");
        }
        if (options.Timeouts.Total < options.Timeouts.Attempt || options.Timeouts.Total > MaximumDuration)
        {
            failures.Add($"Timeouts:Total must be at least Timeouts:Attempt and at most {MaximumDuration}.");
        }
        if (options.Retry.Count < 0)
        {
            failures.Add("Retry:Count must not be negative.");
        }
        ValidateDuration(options.Retry.BaseDelay, TimeSpan.Zero, "Retry:BaseDelay", failures);
        if (options.CircuitBreaker.Failures < MinimumCircuitBreakerFailures)
        {
            failures.Add($"CircuitBreaker:Failures must be at least {MinimumCircuitBreakerFailures}.");
        }
        ValidateDuration(options.CircuitBreaker.SamplingDuration, MinimumCircuitBreakerDuration, "CircuitBreaker:SamplingDuration", failures);
        ValidateDuration(options.CircuitBreaker.BreakDuration, MinimumCircuitBreakerDuration, "CircuitBreaker:BreakDuration", failures);
    }

    private static void ValidateDuration(TimeSpan value, TimeSpan minimum, string setting, List<string> failures)
    {
        if (value < minimum || value > MaximumDuration)
        {
            failures.Add($"{setting} must be between {minimum} and {MaximumDuration}.");
        }
    }
}
