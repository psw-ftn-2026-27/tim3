namespace Shared.Infrastructure.ExternalServices;

public enum ExternalServiceUnavailableReason
{
    // The service needs a key and none is set.
    NotConfigured,
    // The service failed, timed out, refused the request, or its circuit is open.
    Unavailable,
    // Today's quota is spent; the service is not called again before the next UTC day.
    QuotaExhausted
}
