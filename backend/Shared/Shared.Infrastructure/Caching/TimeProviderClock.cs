using Microsoft.Extensions.Internal;

namespace Shared.Infrastructure.Caching;

// MemoryCache reads the time through ISystemClock, not TimeProvider. This adapter lets tests
// move time through TimeProvider and see entries expire without waiting.
internal sealed class TimeProviderClock : ISystemClock
{
    private readonly TimeProvider _time;

    public TimeProviderClock(TimeProvider time)
    {
        _time = time;
    }

    public DateTimeOffset UtcNow => _time.GetUtcNow();
}
