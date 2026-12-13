namespace Shared.Infrastructure.ExternalServices;

// The innermost handler, so every attempt that would reach the network, retries included,
// takes one request from the daily quota. When the quota is spent, nothing is sent.
internal sealed class DailyQuotaHandler : DelegatingHandler
{
    private readonly DailyQuota _quota;

    public DailyQuotaHandler(DailyQuota quota)
    {
        _quota = quota;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (!_quota.TryConsume())
        {
            return Task.FromException<HttpResponseMessage>(new DailyQuotaExhaustedException());
        }

        // The one place our code forwards a CancellationToken: the resilience timeouts end an
        // attempt by cancelling this token (backend/AGENTS.md, Conventions).
        return base.SendAsync(request, cancellationToken);
    }
}
