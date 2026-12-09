using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Shared.Infrastructure.ExternalServices;

public static class ExternalServiceExtensions
{
    /// <summary>
    /// Registers an adapter of an external service as a typed <see cref="HttpClient"/> client,
    /// with its settings read from <c>ExternalServices:&lt;name&gt;</c> and checked at startup.
    /// Every request passes, from the outside in: the key handler, the resilience pipeline
    /// (see <see cref="ExternalServicePipeline"/>), and the daily quota.
    /// </summary>
    public static IHttpClientBuilder AddExternalService<TClient, TImplementation>(
        this IServiceCollection services, IConfiguration configuration, string name)
        where TClient : class
        where TImplementation : class, TClient
    {
        services.TryAddSingleton(TimeProvider.System);

        services.AddOptions<ExternalServiceOptions>(name)
            .Bind(configuration.GetSection($"ExternalServices:{name}"))
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<ExternalServiceOptions>>(new ExternalServiceOptionsValidator(name));
        services.AddSingleton(provider => new ExternalServiceState(
            name,
            provider.GetRequiredService<IOptionsMonitor<ExternalServiceOptions>>().Get(name),
            provider.GetRequiredService<TimeProvider>()));

        var client = services.AddHttpClient<TClient, TImplementation>(name, (provider, http) =>
        {
            var options = StateOf(provider, name).Options;
            http.BaseAddress = new Uri(options.BaseUrl);
            http.DefaultRequestHeaders.UserAgent.ParseAdd(options.UserAgent);
            // The resilience pipeline times the attempts, but HttpClient reads the answer's body
            // after the pipeline has returned. Its own timeout bounds the whole call, body
            // included, so a service that sends the headers and then stalls cannot hang it.
            http.Timeout = options.Timeouts.Total;
        });

        // Redirects are not followed: a key sent in a header would travel on to the other
        // address. A service that answers with a redirect ends as unavailable.
        client.ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false });
        client.AddHttpMessageHandler(provider => new ApiKeyHandler(StateOf(provider, name).Options));
        client.AddResilienceHandler(name, (pipeline, context) => ExternalServicePipeline.Configure(
            pipeline, StateOf(context.ServiceProvider, name), context.ServiceProvider.GetRequiredService<TimeProvider>()));
        client.AddHttpMessageHandler(provider => new DailyQuotaHandler(StateOf(provider, name).Quota));

        // A key sent in a header is never logged; the HttpClient logs already hide query values.
        client.RedactLoggedHeaders(_ => true);

        return client;
    }

    private static ExternalServiceState StateOf(IServiceProvider provider, string name)
    {
        return provider.GetServices<ExternalServiceState>().Single(state => state.Name == name);
    }
}
