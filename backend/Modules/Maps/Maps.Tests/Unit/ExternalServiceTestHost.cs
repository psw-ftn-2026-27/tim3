using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Shared.Infrastructure.ExternalServices;

namespace Maps.Tests.Unit;

// Registers an adapter through the shared AddExternalService, exactly as a module does, but with
// a fake handler in place of the network. Time is the system clock unless a test hands in a
// ManualTimeProvider to move time by hand.
public static class ExternalServiceTestHost
{
    // Settings of a well-behaved service; a test overrides only what it is about. The rate is high
    // and retries have no delay, so a test waits at most a few milliseconds for a retry's turn.
    public static Dictionary<string, string?> Settings(string name)
    {
        var prefix = $"ExternalServices:{name}";
        return new Dictionary<string, string?>
        {
            [$"{prefix}:BaseUrl"] = "https://service.test/",
            [$"{prefix}:UserAgent"] = "Explorer/1.0",
            [$"{prefix}:Authentication"] = "None",
            [$"{prefix}:AttemptTimeout"] = "00:00:10",
            [$"{prefix}:TotalTimeout"] = "00:00:30",
            [$"{prefix}:RequestsPerSecond"] = "100",
            [$"{prefix}:QueueLimit"] = "10",
            [$"{prefix}:RetryCount"] = "2",
            [$"{prefix}:RetryBaseDelay"] = "00:00:00",
            [$"{prefix}:CircuitBreakerFailures"] = "5",
            [$"{prefix}:CircuitBreakerSamplingDuration"] = "00:00:30",
            [$"{prefix}:CircuitBreakerBreakDuration"] = "00:00:30",
        };
    }

    public static void Register<TClient, TImplementation>(
        IServiceCollection services, string name, IDictionary<string, string?> settings, HttpMessageHandler network)
        where TClient : class
        where TImplementation : class, TClient
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        services.AddExternalService<TClient, TImplementation>(configuration, name)
            .ConfigurePrimaryHttpMessageHandler(() => network);
    }

    public static TClient Client<TClient, TImplementation>(
        string name, IDictionary<string, string?> settings, HttpMessageHandler network,
        TimeProvider? time = null, ILoggerProvider? logs = null)
        where TClient : class
        where TImplementation : class, TClient
    {
        var services = new ServiceCollection();
        services.AddLogging(logging =>
        {
            logging.SetMinimumLevel(LogLevel.Trace);
            if (logs is not null)
            {
                logging.AddProvider(logs);
            }
        });
        services.AddSingleton(time ?? TimeProvider.System);
        Register<TClient, TImplementation>(services, name, settings, network);
        return services.BuildServiceProvider().GetRequiredService<TClient>();
    }
}
