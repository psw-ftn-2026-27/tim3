using Administration.Core.CacheAdministration;

namespace Administration.Core;

public interface IServerCaches
{
    List<CacheOverviewDto> GetOverview();

    /// <summary>
    /// Removes every entry of the cache with the given name and returns false when no cache
    /// has that name.
    /// </summary>
    bool Clear(string name);
}
