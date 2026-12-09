using Administration.Core;
using Administration.Core.CacheAdministration;
using Shared.Infrastructure.Caching;

namespace Administration.Infrastructure;

// Every cache registered with AddNamedCache is also registered as the base type NamedCache,
// so a cache added by any module appears here without a change to this class.
internal sealed class ServerCaches : IServerCaches
{
    private readonly List<NamedCache> _caches;

    public ServerCaches(IEnumerable<NamedCache> caches)
    {
        _caches = caches.ToList();
    }

    public List<CacheOverviewDto> GetOverview()
    {
        return _caches
            .OrderBy(cache => cache.Name)
            .Select(cache => new CacheOverviewDto(
                cache.Name, cache.EntryCount, cache.MaxEntries, cache.Hits, cache.Misses, cache.HitRatio))
            .ToList();
    }

    public bool Clear(string name)
    {
        var cache = _caches.FirstOrDefault(cache => cache.Name == name);
        if (cache is null)
        {
            return false;
        }

        cache.Clear();
        return true;
    }
}
