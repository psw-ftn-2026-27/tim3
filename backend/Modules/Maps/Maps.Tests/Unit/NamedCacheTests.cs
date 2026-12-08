using FluentAssertions;
using Shared.Infrastructure.Caching;
using Xunit;

namespace Maps.Tests.Unit;

// Zajednički mehanizam keša iz Shared.Infrastructure; testovi su ovde jer Maps je njegov prvi korisnik.
public class NamedCacheTests
{
    private static readonly TimeSpan EntryLifetime = TimeSpan.FromHours(24);

    [Fact]
    public void Entry_expires_when_the_cache_lifetime_passes()
    {
        var time = new ManualTimeProvider();
        var cache = Cache(time, maxEntries: 10);
        cache.Store("route", "walking route");
        time.Advance(EntryLifetime);

        var found = cache.Find("route");

        found.Should().BeNull();
    }

    [Fact]
    public void Full_cache_drops_the_entry_unused_for_the_longest_time()
    {
        var time = new ManualTimeProvider();
        var cache = Cache(time, maxEntries: 2);
        cache.Store("first", "first route");
        time.Advance(TimeSpan.FromMinutes(1));
        cache.Store("second", "second route");
        time.Advance(TimeSpan.FromMinutes(1));
        cache.Find("first");
        time.Advance(TimeSpan.FromMinutes(1));

        cache.Store("third", "third route");

        cache.Find("second").Should().BeNull();
        cache.Find("first").Should().Be("first route");
        cache.Find("third").Should().Be("third route");
    }

    private static NamedCache<string, string> Cache(TimeProvider time, int maxEntries)
    {
        return new NamedCache<string, string>("Routes", EntryLifetime, maxEntries, time);
    }
}
