namespace Administration.Core.CacheAdministration;

public sealed class CacheAdministrationQueries
{
    private readonly IServerCaches _caches;

    public CacheAdministrationQueries(IServerCaches caches)
    {
        _caches = caches;
    }

    public List<CacheOverviewDto> GetOverview()
    {
        return _caches.GetOverview();
    }
}
