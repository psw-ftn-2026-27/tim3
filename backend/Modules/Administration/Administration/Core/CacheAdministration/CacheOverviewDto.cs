namespace Administration.Core.CacheAdministration;

public sealed record CacheOverviewDto(
    string Name,
    int EntryCount,
    int MaxEntries,
    long Hits,
    long Misses,
    double? HitRatio);
