using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Maps.Core;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Maps.Tests.Integration;

// The health check belongs to the host and lists every registered external service, Weather's
// OpenMeteo and Identity's GoogleKeys included. Maps registered the first ones, so the test lives with their fakes.
public class ExternalServiceHealthQueryTests : BaseIntegrationTest
{
    public ExternalServiceHealthQueryTests(MapsApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Health_check_shows_the_state_of_every_external_service_without_calling_any_of_them()
    {
        var client = Factory.CreateClient();
        var routingCallsBefore = Routing().Calls;
        var geocodingCallsBefore = Geocoding().Calls;

        var response = await client.GetAsync("/health");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<HealthBody>(JsonOptions);
        body!.Status.Should().Be("Healthy");
        body.Services.Should().BeEquivalentTo(
        [
            new ServiceBody("Osrm", true, false, false),
            new ServiceBody("Nominatim", true, false, false),
            new ServiceBody("OpenMeteo", true, false, false),
            new ServiceBody("GoogleKeys", true, false, false),
        ]);
        Routing().Calls.Should().Be(routingCallsBefore);
        Geocoding().Calls.Should().Be(geocodingCallsBefore);
    }

    private FakeRoutingService Routing() =>
        (FakeRoutingService)Factory.Services.GetRequiredService<IRoutingService>();

    private FakeReverseGeocodingService Geocoding() =>
        (FakeReverseGeocodingService)Factory.Services.GetRequiredService<IReverseGeocodingService>();

    private sealed record HealthBody(string Status, List<ServiceBody> Services);

    private sealed record ServiceBody(string Name, bool Configured, bool CircuitBreakerOpen, bool QuotaExhausted);
}
