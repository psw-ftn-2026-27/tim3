namespace Weather.Tests.Unit;

// A clock that always shows the same moment, so a test knows when the forecast was retrieved.
// Timers and timestamps stay those of the system clock.
public sealed class FixedTimeProvider : TimeProvider
{
    private readonly DateTimeOffset _now;

    public FixedTimeProvider(DateTimeOffset now)
    {
        _now = now;
    }

    public override DateTimeOffset GetUtcNow()
    {
        return _now;
    }
}
