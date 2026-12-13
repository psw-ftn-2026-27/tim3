using Identity.Core;
using Shared.Infrastructure.Caching;

namespace Identity.Infrastructure;

internal sealed class DisplayNameCache : IDisplayNameCache
{
    public const string Name = "DisplayNames";

    private readonly NamedCache<Guid, string> _cache;

    public DisplayNameCache(NamedCache<Guid, string> cache)
    {
        _cache = cache;
    }

    public string? Find(Guid userId)
    {
        return _cache.Find(userId);
    }

    public void Store(Guid userId, string displayName)
    {
        _cache.Store(userId, displayName);
    }
}
