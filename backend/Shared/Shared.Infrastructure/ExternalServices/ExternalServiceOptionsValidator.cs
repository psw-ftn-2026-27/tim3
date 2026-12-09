using Microsoft.Extensions.Options;

namespace Shared.Infrastructure.ExternalServices;

// Checks one service's settings when the server starts, so a wrong value stops startup instead
// of the first call. Messages name the service and the setting, never the key's value.
internal sealed class ExternalServiceOptionsValidator : IValidateOptions<ExternalServiceOptions>
{
    // Lower bounds the resilience library itself enforces on a circuit breaker.
    private const int MinimumCircuitBreakerFailures = 2;
    private static readonly TimeSpan MinimumCircuitBreakerDuration = TimeSpan.FromMilliseconds(500);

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
        if (options.AttemptTimeout <= TimeSpan.Zero)
        {
            failures.Add("AttemptTimeout must be positive.");
        }
        if (options.TotalTimeout < options.AttemptTimeout)
        {
            failures.Add("TotalTimeout must be at least AttemptTimeout.");
        }
        if (options.RequestsPerSecond <= 0)
        {
            failures.Add("RequestsPerSecond must be positive.");
        }
        if (options.QueueLimit <= 0)
        {
            failures.Add("QueueLimit must be positive, so requests over the limit wait instead of failing.");
        }
        if (options.DailyQuota <= 0)
        {
            failures.Add("DailyQuota must be positive when it is set.");
        }
        if (options.RetryCount <= 0)
        {
            failures.Add("RetryCount must be positive.");
        }
        if (options.RetryBaseDelay < TimeSpan.Zero)
        {
            failures.Add("RetryBaseDelay must not be negative.");
        }
        if (options.CircuitBreakerFailures < MinimumCircuitBreakerFailures)
        {
            failures.Add($"CircuitBreakerFailures must be at least {MinimumCircuitBreakerFailures}.");
        }
        if (options.CircuitBreakerSamplingDuration < MinimumCircuitBreakerDuration
            || options.CircuitBreakerBreakDuration < MinimumCircuitBreakerDuration)
        {
            failures.Add($"CircuitBreakerSamplingDuration and CircuitBreakerBreakDuration must be at least {MinimumCircuitBreakerDuration}.");
        }

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures.Select(failure => $"External service {_name}: {failure}"));
    }
}
