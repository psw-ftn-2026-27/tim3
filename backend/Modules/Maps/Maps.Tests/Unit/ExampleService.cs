using System.Net;
using Shared.Infrastructure.ExternalServices;

namespace Maps.Tests.Unit;

public interface IExampleService
{
    Task<ExternalServiceResult<string>> FindAsync(string query);
}

// The smallest adapter written the way the shared support expects: it reads the service's answer
// and leaves every failure to ExternalServiceCall.
public sealed class ExampleService : IExampleService
{
    private readonly HttpClient _http;

    public ExampleService(HttpClient http)
    {
        _http = http;
    }

    public Task<ExternalServiceResult<string>> FindAsync(string query)
    {
        return ExternalServiceCall.GetAsync(_http, $"find?q={query}", ReadAsync);
    }

    private static async Task<ExternalServiceResult<string>> ReadAsync(HttpResponseMessage response)
    {
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return ExternalServiceResult<string>.NoResult();
        }

        response.EnsureSuccessStatusCode();
        return ExternalServiceResult<string>.Success(await response.Content.ReadAsStringAsync());
    }
}
