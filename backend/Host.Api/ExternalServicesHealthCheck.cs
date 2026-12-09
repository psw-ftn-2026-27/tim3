using Microsoft.Extensions.Diagnostics.HealthChecks;
using Shared.Infrastructure.ExternalServices;

namespace Host.Api;

// Reports what the server already knows about every registered external service: whether it is
// configured, whether its circuit breaker is open, and whether today's quota is spent. It never
// calls a service. Degraded when any service cannot be used right now.
public sealed class ExternalServicesHealthCheck : IHealthCheck
{
    private readonly IEnumerable<ExternalServiceState> _services;

    public ExternalServicesHealthCheck(IEnumerable<ExternalServiceState> services)
    {
        _services = services;
    }

    // The token is forced by IHealthCheck and ignored (backend/AGENTS.md, Conventions).
    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var statuses = _services.Select(service => service.GetStatus()).ToList();
        var data = statuses.ToDictionary(status => status.Name, status => (object)status);

        var allUsable = statuses.All(status => status.Configured && !status.CircuitBreakerOpen && !status.QuotaExhausted);
        var result = allUsable ? HealthCheckResult.Healthy(data: data) : HealthCheckResult.Degraded(data: data);
        return Task.FromResult(result);
    }
}
