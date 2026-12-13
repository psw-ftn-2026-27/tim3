using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Shared.Infrastructure.ExternalServices;

namespace Maps.Tests.Unit;

// Registers an adapter through the shared AddExternalService, exactly as a module does, but with
// a fake handler in place of the network. Time is the system clock unless a test hands in a
// ManualTimeProvider to move time by hand. Even then, Timeouts:Total is measured by two clocks:
// the pipeline's by the test's TimeProvider, and HttpClient's own timeout by real time. Keep
// Total well above what a test really waits, or the test fails at random on a slow machine.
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

    // The shared state of the one registered service, the same object the health check reads.
    public static ExternalServiceState State(IServiceProvider services)
    {
        return services.GetServices<ExternalServiceState>().Single();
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
        return Services<TClient, TImplementation>(name, settings, network, time, logs).GetRequiredService<TClient>();
    }

    // The whole container, for a test that also looks at the service's shared state.
    public static IServiceProvider Services<TClient, TImplementation>(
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
        return services.BuildServiceProvider();
    }
}
