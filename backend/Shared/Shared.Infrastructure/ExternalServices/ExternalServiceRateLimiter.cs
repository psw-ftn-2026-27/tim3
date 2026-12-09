using System.Threading.RateLimiting;

namespace Shared.Infrastructure.ExternalServices;

/// <summary>
/// One per service: requests leave at least 1 / RequestsPerSecond apart, and a request that
/// comes too early waits in line for its turn instead of failing. Only when QueueLimit requests
/// are already waiting is the next one refused.
/// </summary>
/// <remarks>
/// Written here instead of using TokenBucketRateLimiter or FixedWindowRateLimiter, because those
/// measure time with their own clock and ignore TimeProvider, so a test could not move their time.
/// </remarks>
internal sealed class ExternalServiceRateLimiter : RateLimiter
{
    private static readonly RateLimitLease Granted = new Lease(true);
    private static readonly RateLimitLease Refused = new Lease(false);

    private readonly TimeSpan _spacing;
    private readonly int _queueLimit;
    private readonly TimeProvider _time;
    private readonly object _lock = new();
    private DateTimeOffset _nextTurn;
    private int _waiting;

    public ExternalServiceRateLimiter(int requestsPerSecond, int queueLimit, TimeProvider time)
    {
        _spacing = TimeSpan.FromSeconds(1) / requestsPerSecond;
        _queueLimit = queueLimit;
        _time = time;
    }

    public override TimeSpan? IdleDuration => null;

    public override RateLimiterStatistics? GetStatistics()
    {
        return null;
    }

    protected override RateLimitLease AttemptAcquireCore(int permitCount)
    {
        lock (_lock)
        {
            var now = _time.GetUtcNow();
            if (now < _nextTurn)
            {
                return Refused;
            }

            _nextTurn = now + _spacing;
            return Granted;
        }
    }

    // The token is forced by RateLimiter; it comes from the resilience pipeline, whose total
    // timeout ends the wait through it (backend/AGENTS.md, Conventions).
    protected override async ValueTask<RateLimitLease> AcquireAsyncCore(int permitCount, CancellationToken cancellationToken)
    {
        TimeSpan wait;
        lock (_lock)
        {
            var now = _time.GetUtcNow();
            var turn = _nextTurn > now ? _nextTurn : now;
            wait = turn - now;
            if (wait > TimeSpan.Zero && _waiting >= _queueLimit)
            {
                return Refused;
            }

            // The turn is taken now, so requests leave in the order they arrived.
            _nextTurn = turn + _spacing;
            if (wait > TimeSpan.Zero)
            {
                _waiting++;
            }
        }

        if (wait > TimeSpan.Zero)
        {
            try
            {
                await Task.Delay(wait, _time, cancellationToken);
            }
            finally
            {
                lock (_lock)
                {
                    _waiting--;
                }
            }
        }

        return Granted;
    }

    private sealed class Lease : RateLimitLease
    {
        public Lease(bool isAcquired)
        {
            IsAcquired = isAcquired;
        }

        public override bool IsAcquired { get; }

        public override IEnumerable<string> MetadataNames => [];

        public override bool TryGetMetadata(string metadataName, out object? metadata)
        {
            metadata = null;
            return false;
        }
    }
}
