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
        var entryLifetime = TimeSpan.Parse(Required(settings, "EntryLifetime"), CultureInfo.InvariantCulture);
        var maxEntries = int.Parse(Required(settings, "MaxEntries"), CultureInfo.InvariantCulture);

        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton(provider =>
            new NamedCache<TKey, TValue>(name, entryLifetime, maxEntries, provider.GetRequiredService<TimeProvider>()));
        services.AddSingleton<NamedCache>(provider => provider.GetRequiredService<NamedCache<TKey, TValue>>());

        return services;
    }

    private static string Required(IConfigurationSection settings, string key)
    {
        return settings[key] ?? throw new InvalidOperationException($"{settings.Path}:{key} is not configured.");
    }
}
