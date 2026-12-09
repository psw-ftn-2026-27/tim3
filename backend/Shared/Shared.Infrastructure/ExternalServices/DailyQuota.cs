namespace Shared.Infrastructure.ExternalServices;

// Counts one service's requests in the current UTC day and starts again from zero when the day
// changes. It lives in the memory of one server instance, one per service. It is a counter the
// server decides on, not a cache.
internal sealed class DailyQuota
{
    private readonly int? _limit;
    private readonly TimeProvider _time;
    private readonly object _lock = new();
    private DateOnly _day;
    private int _used;

    public DailyQuota(int? limit, TimeProvider time)
    {
        _limit = limit;
        _time = time;
    }

    public bool IsExhausted
    {
        get
        {
            if (_limit is null)
            {
                return false;
            }

            lock (_lock)
            {
                StartNewDayIfNeeded();
                return _used >= _limit;
            }
        }
    }

    // Takes one request from today's quota; false when nothing is left.
    public bool TryConsume()
    {
        if (_limit is null)
        {
            return true;
        }

        lock (_lock)
        {
            StartNewDayIfNeeded();
            if (_used >= _limit)
            {
                return false;
            }

            _used++;
            return true;
        }
    }

    private void StartNewDayIfNeeded()
    {
        var today = DateOnly.FromDateTime(_time.GetUtcNow().UtcDateTime);
        if (today != _day)
        {
            _day = today;
            _used = 0;
        }
    }
}
