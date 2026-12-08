using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace Shared.Infrastructure.Caching;

/// <summary>
/// One named in-memory cache: entries live for <see cref="EntryLifetime"/>, and when the cache
/// holds <see cref="MaxEntries"/> entries, storing a new one first drops the entry unused for
/// the longest time. Every lookup counts as a hit or a miss, from server start; clearing the
/// cache removes its entries but keeps the counts. Every named cache is also registered as this
/// base type, so integration tests can clear all of them on reseed and the Administration module
/// can show and clear each of them.
/// </summary>
public abstract class NamedCache
{
    // Compact(fraction) removes (int)(Count * fraction) entries. With exactly 1 / Count the
    // product can round down to 0 (e.g. 49 * (1.0 / 49)), so the fraction gets a margin of half
    // an entry and always removes exactly one.
    private const double OneEntryWithMargin = 1.5;

    private readonly MemoryCache _entries;
    private long _hits;
    private long _misses;

    public string Name { get; }
    public TimeSpan EntryLifetime { get; }
    public int MaxEntries { get; }

    public int EntryCount => _entries.Count;
    public long Hits => Interlocked.Read(ref _hits);
    public long Misses => Interlocked.Read(ref _misses);

    /// <summary>
    /// Hits divided by all lookups, between 0 and 1; null while the cache has had no lookup.
    /// </summary>
    public double? HitRatio
    {
        get
        {
            var hits = Hits;
            var lookups = hits + Misses;
            return lookups == 0 ? null : (double)hits / lookups;
        }
    }

    protected NamedCache(string name, TimeSpan entryLifetime, int maxEntries, TimeProvider time)
    {
        if (entryLifetime <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(entryLifetime), $"Cache {name} needs a positive entry lifetime.");
        }

        if (maxEntries <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxEntries), $"Cache {name} needs a positive maximum number of entries.");
        }

        Name = name;
        EntryLifetime = entryLifetime;
        MaxEntries = maxEntries;
        _entries = new MemoryCache(Options.Create(new MemoryCacheOptions { Clock = new TimeProviderClock(time) }));
    }

    public void Clear()
    {
        _entries.Clear();
    }

    protected object? FindEntry(object key)
    {
        // Interlocked, because one cache serves concurrent requests.
        if (_entries.TryGetValue(key, out var value))
        {
            Interlocked.Increment(ref _hits);
            return value;
        }

        Interlocked.Increment(ref _misses);
        return null;
    }

    protected void StoreEntry(object key, object value)
    {
        // MemoryCache's own SizeLimit would reject the new entry and compact in the background;
        // compacting here, synchronously, drops expired entries first and then the least
        // recently used one, before the new entry goes in.
        if (_entries.Count >= MaxEntries)
        {
            _entries.Compact(OneEntryWithMargin / _entries.Count);
        }

        _entries.Set(key, value, EntryLifetime);
    }
}

public sealed class NamedCache<TKey, TValue> : NamedCache
    where TKey : notnull
    where TValue : class
{
    public NamedCache(string name, TimeSpan entryLifetime, int maxEntries, TimeProvider time)
        : base(name, entryLifetime, maxEntries, time)
    {
    }

    public TValue? Find(TKey key)
    {
        return (TValue?)FindEntry(key);
    }

    public void Store(TKey key, TValue value)
    {
        StoreEntry(key, value);
    }
}
