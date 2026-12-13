using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shared.Infrastructure.ExternalServices;

namespace Weather.Tests.Unit;

// Registers an adapter through the shared AddExternalService, exactly as the module does, but with
// a fake handler in place of the network. Time is the system clock unless a test hands in its own.
public static class ExternalServiceTestHost
{
    // Settings of a well-behaved service; the rate is high and retries have no delay.
    public static Dictionary<string, string?> Settings(string name)
    {
        var prefix = $"ExternalServices:{name}";
        return new Dictionary<string, string?>
        {
            [$"{prefix}:BaseUrl"] = "https://service.test/",
            [$"{prefix}:UserAgent"] = "Explorer/1.0",
            [$"{prefix}:Authentication"] = "None",
            [$"{prefix}:Timeouts:Attempt"] = "00:00:10",
            [$"{prefix}:Timeouts:Total"] = "00:00:30",
            [$"{prefix}:Limits:RequestsPerSecond"] = "100",
            [$"{prefix}:Limits:QueueLimit"] = "10",
            [$"{prefix}:Retry:Count"] = "2",
            [$"{prefix}:Retry:BaseDelay"] = "00:00:00",
            [$"{prefix}:CircuitBreaker:Failures"] = "5",
            [$"{prefix}:CircuitBreaker:SamplingDuration"] = "00:00:30",
            [$"{prefix}:CircuitBreaker:BreakDuration"] = "00:00:30",
        };
    }

    public static TClient Client<TClient, TImplementation>(
        string name, IDictionary<string, string?> settings, HttpMessageHandler network, TimeProvider? time = null)
        where TClient : class
        where TImplementation : class, TClient
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(time ?? TimeProvider.System);
        services.AddExternalService<TClient, TImplementation>(configuration, name)
            .ConfigurePrimaryHttpMessageHandler(() => network);
        return services.BuildServiceProvider().GetRequiredService<TClient>();
    }
}
