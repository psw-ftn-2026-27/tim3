using System.Net;
using System.Text;

namespace Identity.Tests.Unit;

// Stands in for the network: every request gets the same prepared answer of the service.
public sealed class FakeHttpHandler : HttpMessageHandler
{
    private readonly string _body;

    public FakeHttpHandler(string body)
    {
        _body = body;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(_body, Encoding.UTF8, "application/json")
        });
    }
}
