# External services

Shared support for calling a service outside the application (OSRM, Nominatim, Open-Meteo, an
AI API). A team that adds a service writes configuration and one adapter; it never changes
this folder. Every call gets the same protection:

- the key comes from configuration and never appears in a log, an exception message, or
  `ToString`;
- at most `Limits:RequestsPerSecond` requests leave per second; the rest wait in a queue of
  `Limits:QueueLimit` (one more is refused as unavailable), and a retried attempt waits for
  its turn too;
- transient failures (network error, timeout, 5xx, 408, 429) of GET requests are retried
  `Retry:Count` times with growing, jittered delays, honouring `Retry-After`; any other 4xx is
  never retried; `Retry:Count` 0 turns retries off;
- every attempt has `Timeouts:Attempt`, the whole call `Timeouts:Total`, which includes
  reading the answer's body, so a service that sends the headers and then stalls ends as
  `Unavailable` once `Timeouts:Total` has passed;
- when at least `CircuitBreaker:Failures` attempts were made within
  `CircuitBreaker:SamplingDuration` and every one of them failed, the service is not called
  for `CircuitBreaker:BreakDuration` (one success in the window keeps it closed, so this is
  not a count of failures in a row);
- an optional `Limits:DailyQuota` counts requests per UTC day; once spent, nothing is sent
  until the next day;
- while the circuit is open or today's quota is spent, a call is refused at once, with the
  matching reason, without waiting in the queue;
- redirects are not followed, so a key sent in a header never travels on to another
  address; a service that answers with a redirect ends as `Unavailable`;
- `GET /health` shows, per service, whether it is configured, whether its circuit is open,
  and whether today's quota is spent, without calling it.

Every call ends in one `ExternalServiceResult<T>`: `Success` with a value, `NoResult` (the
service answered that there is nothing), or `Unavailable` with a reason: `NotConfigured`,
`Unavailable`, or `QuotaExhausted`. The adapter's caller never gets an exception from the
service.

The pipeline, outer to inner: key handler -> total timeout -> retry -> rate limiter ->
circuit breaker -> attempt timeout -> daily quota -> network. Before an attempt takes its
turn in the rate limiter, it is refused when the circuit is open and its break is not over,
or when today's quota is spent; a retried attempt is checked again and waits for its own
turn. The circuit breaker still counts only attempts that got a turn, and the quota is still
taken by each attempt right before the network. Limits and quota live in the memory of one
server instance.

HttpClient reads the answer's body after the pipeline has returned, so the body is bounded by
HttpClient's own timeout, set to `Timeouts:Total`, not by `Timeouts:Attempt`. For the same
reason a failure while reading the body (the connection drops halfway) ends as
`Unavailable` but is neither retried nor counted by the circuit breaker.

## Adding a service

Example: a currency-exchange service that takes its key in a header.

**1. Configuration** in `Host.Api/appsettings.json`, everything except the key:

```json
"ExternalServices": {
  "ExchangeRates": {
    "BaseUrl": "https://api.rates.example/v1/",
    "UserAgent": "Explorer/1.0",
    "Authentication": "Header",
    "KeyName": "X-Api-Key",
    "Required": false,
    "Timeouts": {
      "Attempt": "00:00:10",
      "Total": "00:00:30"
    },
    "Limits": {
      "RequestsPerSecond": 5,
      "QueueLimit": 20,
      "DailyQuota": 1000
    },
    "Retry": {
      "Count": 2,
      "BaseDelay": "00:00:01"
    },
    "CircuitBreaker": {
      "Failures": 5,
      "SamplingDuration": "00:00:30",
      "BreakDuration": "00:00:30"
    }
  }
}
```

`Authentication` is `None` (no key), `Header`, or `Query`; `KeyName` names the header or the
query parameter. Leave `Limits:DailyQuota` out for no daily limit. Every value is checked when the
server starts; a wrong one stops startup with a message naming the service and the setting.

**2. The key**, never in a file under version control. Locally, with user-secrets on `Host.Api`:

```
dotnet user-secrets set "ExternalServices:ExchangeRates:ApiKey" "<key>" --project Host.Api
```

On a server, as the environment variable `ExternalServices__ExchangeRates__ApiKey`. A service with
`"Required": true` and no key stops the server at startup. An optional one without a key
answers `Unavailable` / `NotConfigured` on every call, without touching the network.

**3. A port** where the module's other ports live, returning the shared outcome:

```csharp
public interface IExchangeRateService
{
    Task<ExternalServiceResult<ExchangeRateDto>> FindRateAsync(Currency from, Currency to);
}
```

**4. The adapter** in the module's `Infrastructure`. It receives the protected `HttpClient`,
calls through `ExternalServiceCall.GetAsync`, and only reads the answer. It never adds the
key, a timeout, a retry, or a try/catch.

```csharp
internal sealed class ExchangeRateService : IExchangeRateService
{
    public const string ServiceName = "ExchangeRates";

    private readonly HttpClient _http;

    public ExchangeRateService(HttpClient http)
    {
        _http = http;
    }

    public Task<ExternalServiceResult<ExchangeRateDto>> FindRateAsync(Currency from, Currency to)
    {
        var address = string.Create(CultureInfo.InvariantCulture, $"rates?from={from.Code}&to={to.Code}");
        return ExternalServiceCall.GetAsync(_http, address, ReadRateAsync);
    }

    private static async Task<ExternalServiceResult<ExchangeRateDto>> ReadRateAsync(HttpResponseMessage response)
    {
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return ExternalServiceResult<ExchangeRateDto>.NoResult();
        }

        // Any other failed status ends as Unavailable.
        response.EnsureSuccessStatusCode();
        var rate = await response.Content.ReadFromJsonAsync<ExchangeRateDto>();
        return ExternalServiceResult<ExchangeRateDto>.Success(rate!);
    }
}
```

**5. Registration** in the module's `AddXxxModule`:

```csharp
services.AddExternalService<IExchangeRateService, ExchangeRateService>(configuration, ExchangeRateService.ServiceName);
```

**6. The caller** (a queries or service class) decides what each outcome means for its use
case. On an HTTP path, `NoResult` usually becomes `NotFoundException` (404) and
`Unavailable` becomes `ServiceUnavailableException` (503); behind a `Contracts` method the
outcome is returned as a value instead, so the calling module never fails because the
service is down. Maps' `WalkingRoutesQueries` (HTTP path) and `MapsApi` and Weather's
`WeatherApi` (contract) are the references.

When the same answer may be asked for by several requests at once, the caller runs the call
through `SingleFlight<TKey, TResult>`, so one call per key is in flight and the others wait
for its result; when it may fall back on a last known answer, it keeps one in a second
cache. Both are described under Caching in `backend/AGENTS.md`; Maps and Weather are the
references.

**7. Tests.** Integration tests never reach the service: a hand-written fake implements the
port and the module's factory swaps it in (Maps' `FakeRoutingService`, Weather's
`FakeForecastService`). The adapter's own reading of the answer is unit tested through
`AddExternalService` with a fake `HttpMessageHandler` (`ExternalServiceTestHost` and
`FakeHttpHandler` in Maps and in Weather).
