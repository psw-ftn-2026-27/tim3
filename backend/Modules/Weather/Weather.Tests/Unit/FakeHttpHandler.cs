using System.Net;
using System.Text;

namespace Weather.Tests.Unit;

// Stands in for the network: every request gets the same prepared answer of the service.
public sealed class FakeHttpHandler : HttpMessageHandler
{
    private readonly HttpStatusCode _status;
    private readonly string _body;

    public FakeHttpHandler(HttpStatusCode status, string body)
    {
        _status = status;
        _body = body;
    }

    // Poslednji zahtev koji je adapter poslao, da testovi provere adresu.
    public HttpRequestMessage? LastRequest { get; private set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        LastRequest = request;
        var response = new HttpResponseMessage(_status)
        {
            Content = new StringContent(_body, Encoding.UTF8, "application/json"),
        };
        return Task.FromResult(response);
    }
}
