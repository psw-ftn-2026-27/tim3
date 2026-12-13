namespace Shared.Infrastructure.ExternalServices;

// What the server already knows about one service, read without calling it.
public sealed record ExternalServiceStatus(string Name, bool Configured, bool CircuitBreakerOpen, bool QuotaExhausted);
