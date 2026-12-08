using Shared.Domain.Exceptions;

namespace Administration.Core.CacheAdministration;

public sealed class CacheAdministrationService
{
    private readonly IServerCaches _caches;

    public CacheAdministrationService(IServerCaches caches)
    {
        _caches = caches;
    }

    public void Clear(string name)
    {
        if (!_caches.Clear(name))
        {
            throw new NotFoundException($"Cache {name} does not exist.");
        }
    }
}
