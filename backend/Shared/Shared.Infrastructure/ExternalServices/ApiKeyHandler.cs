namespace Shared.Infrastructure.ExternalServices;

// The outermost handler. A service that needs a key and has none is refused here, before the
// rate limiter, the quota, and the network. Otherwise the key is added where the configuration
// says: in a header or in a query parameter.
internal sealed class ApiKeyHandler : DelegatingHandler
{
    private readonly ExternalServiceOptions _options;

    public ApiKeyHandler(ExternalServiceOptions options)
    {
        _options = options;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (!_options.IsConfigured)
        {
            return Task.FromException<HttpResponseMessage>(new ExternalServiceNotConfiguredException());
        }

        if (_options.Authentication == ExternalServiceAuthentication.Header)
        {
            request.Headers.Add(_options.KeyName, _options.ApiKey);
        }
        else if (_options.Authentication == ExternalServiceAuthentication.Query)
        {
            request.RequestUri = WithKeyInQuery(request.RequestUri!);
        }

        // Forwarded for the same reason as in DailyQuotaHandler (backend/AGENTS.md, Conventions).
        return base.SendAsync(request, cancellationToken);
    }

    private Uri WithKeyInQuery(Uri address)
    {
        var parameter = $"{Uri.EscapeDataString(_options.KeyName)}={Uri.EscapeDataString(_options.ApiKey)}";
        var builder = new UriBuilder(address);
        builder.Query = builder.Query.Length > 1 ? $"{builder.Query[1..]}&{parameter}" : parameter;
        return builder.Uri;
    }
}
