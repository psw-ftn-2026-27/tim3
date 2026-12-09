using System.Net;
using System.Text;

namespace Maps.Tests.Unit;

public sealed class FakeHttpHandler : HttpMessageHandler
{
    private readonly IReadOnlyList<HttpStatusCode> _statuses;
    private readonly string _body;
    private int _calls;

    public FakeHttpHandler(HttpStatusCode status, string body)
        : this([status], body)
    {
    }

    // Each request gets the next status from the list, and the last one once the list runs out,
    // so a test can set up a transient failure after which the service answers.
    public FakeHttpHandler(IReadOnlyList<HttpStatusCode> statuses, string body)
    {
        _statuses = statuses;
        _body = body;
    }

    // Poslednji zahtev koji je adapter poslao, da testovi provere adresu i zaglavlja.
    public HttpRequestMessage? LastRequest { get; private set; }

    // How many requests reached the "network".
    public int Calls => _calls;

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var call = Interlocked.Increment(ref _calls);
        LastRequest = request;
        var status = _statuses[Math.Min(call, _statuses.Count) - 1];
        var response = new HttpResponseMessage(status)
        {
            Content = new StringContent(_body, Encoding.UTF8, "application/json"),
        };
        return Task.FromResult(response);
    }
}
