using System.Globalization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Shared.Infrastructure.Caching;

public static class NamedCacheExtensions
{
    /// <summary>
    /// Registers a named cache as a singleton, with its entry lifetime and maximum number of
    /// entries read from <c>Caching:&lt;name&gt;</c>. The cache is also registered as
    /// <see cref="NamedCache"/>, so all caches can be cleared together.
    /// </summary>
    public static IServiceCollection AddNamedCache<TKey, TValue>(
        this IServiceCollection services, IConfiguration configuration, string name)
        where TKey : notnull
        where TValue : class
    {
        var settings = configuration.GetSection($"Caching:{name}");
        var entryLifetime = EntryLifetime(settings);
        var maxEntries = int.Parse(Required(settings, "MaxEntries"), CultureInfo.InvariantCulture);

        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton(provider =>
            new NamedCache<TKey, TValue>(name, entryLifetime, maxEntries, provider.GetRequiredService<TimeProvider>()));
        services.AddSingleton<NamedCache>(provider => provider.GetRequiredService<NamedCache<TKey, TValue>>());

        return services;
    }

    /// <summary>
    /// Registers the cache of last known answers that stands behind the fresh cache
    /// <paramref name="freshName"/>: a named cache of <see cref="LastKnown{T}"/> values, read
    /// from <c>Caching:&lt;name&gt;</c>. Its entries must outlive the fresh ones, otherwise
    /// there is never a last known answer left to return, so a shorter or equal lifetime
    /// stops the server at startup.
    /// </summary>
    public static IServiceCollection AddLastKnownCache<TKey, TValue>(
        this IServiceCollection services, IConfiguration configuration, string name, string freshName)
        where TKey : notnull
        where TValue : class
    {
        var lastKnownLifetime = EntryLifetime(configuration.GetSection($"Caching:{name}"));
        var freshLifetime = EntryLifetime(configuration.GetSection($"Caching:{freshName}"));
        if (lastKnownLifetime <= freshLifetime)
        {
            throw new InvalidOperationException(
                $"Caching:{name}:EntryLifetime must be longer than Caching:{freshName}:EntryLifetime.");
        }

        return services.AddNamedCache<TKey, LastKnown<TValue>>(configuration, name);
    }

    private static TimeSpan EntryLifetime(IConfigurationSection settings)
    {
        return TimeSpan.Parse(Required(settings, "EntryLifetime"), CultureInfo.InvariantCulture);
    }

    private static string Required(IConfigurationSection settings, string key)
    {
        return settings[key] ?? throw new InvalidOperationException($"{settings.Path}:{key} is not configured.");
    }
}
