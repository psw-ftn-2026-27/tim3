using FluentAssertions;
using Shared.Infrastructure.Caching;
using Xunit;

namespace Administration.Tests.Unit;

// Counters of the shared cache mechanism in Shared.Infrastructure. They are tested here because
// Administration is their first user, as the expiry and eviction tests live in Maps.Tests.
public class NamedCacheTests
{
    [Fact]
    public void Found_entry_counts_as_a_hit()
    {
        var cache = Cache();
        cache.Store("route", "walking route");

        cache.Find("route");

        cache.Hits.Should().Be(1);
        cache.Misses.Should().Be(0);
    }

    [Fact]
    public void Missing_entry_counts_as_a_miss()
    {
        var cache = Cache();
        cache.Store("route", "walking route");

        cache.Find("other route");

        cache.Hits.Should().Be(0);
        cache.Misses.Should().Be(1);
    }

    [Fact]
    public void Hit_ratio_is_the_hits_divided_by_all_lookups()
    {
        var cache = Cache();
        cache.Store("route", "walking route");
        cache.Find("route");
        cache.Find("other route");
        cache.Find("third route");
        cache.Find("fourth route");

        var hitRatio = cache.HitRatio;

        hitRatio.Should().Be(0.25);
    }

    [Fact]
    public void Cache_without_a_lookup_has_no_hit_ratio()
    {
        var cache = Cache();
        cache.Store("route", "walking route");

        var hitRatio = cache.HitRatio;

        hitRatio.Should().BeNull();
    }

    [Fact]
    public void Clearing_removes_the_entries_and_keeps_the_hits_and_misses()
    {
        var cache = Cache();
        cache.Store("route", "walking route");
        cache.Store("second route", "second walking route");
        cache.Find("route");
        cache.Find("other route");

        cache.Clear();

        cache.EntryCount.Should().Be(0);
        cache.Hits.Should().Be(1);
        cache.Misses.Should().Be(1);
    }

    private static NamedCache<string, string> Cache()
    {
        return new NamedCache<string, string>("Routes", TimeSpan.FromHours(24), 10, TimeProvider.System);
    }
}
