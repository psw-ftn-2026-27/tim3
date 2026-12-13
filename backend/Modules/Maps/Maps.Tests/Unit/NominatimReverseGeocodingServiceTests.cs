using System.Globalization;
using System.Net;
using FluentAssertions;
using Maps.Contracts;
using Maps.Core.UserPositions;
using Maps.Core;
using Maps.Infrastructure;
using Shared.Infrastructure.ExternalServices;
using Xunit;

namespace Maps.Tests.Unit;

public class NominatimReverseGeocodingServiceTests
{
    [Fact]
    public async Task Found_address_becomes_the_city_and_the_country()
    {
        var geocoding = Geocoding(HttpStatusCode.OK,
            """{ "address": { "city": "Novi Sad", "state": "Vojvodina", "country": "Srbija" } }""");

        var place = await geocoding.FindPlaceAsync(new Coordinates(45.26, 19.83));

        place.Should().Be(ExternalServiceResult<Place>.Success(new Place("Novi Sad", "Srbija")));
    }

    [Theory]
    [InlineData("""{ "address": { "town": "Sremski Karlovci", "country": "Srbija" } }""", "Sremski Karlovci")]
    [InlineData("""{ "address": { "village": "Čortanovci", "country": "Srbija" } }""", "Čortanovci")]
    [InlineData("""{ "address": { "country": "Srbija" } }""", null)]
    public async Task Smaller_settlement_is_the_city_and_a_place_outside_any_settlement_has_only_the_country(
        string body, string? city)
    {
        var geocoding = Geocoding(HttpStatusCode.OK, body);

        var place = await geocoding.FindPlaceAsync(new Coordinates(45.20, 19.93));

        place.Should().Be(ExternalServiceResult<Place>.Success(new Place(city, "Srbija")));
    }

    [Fact]
    public async Task Place_is_not_found_when_the_service_cannot_geocode_the_coordinates()
    {
        var geocoding = Geocoding(HttpStatusCode.OK, """{ "error": "Unable to geocode" }""");

        var place = await geocoding.FindPlaceAsync(new Coordinates(43.00, 16.00));

        place.Should().Be(ExternalServiceResult<Place>.NoResult());
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task Any_service_failure_makes_the_service_unavailable(HttpStatusCode status)
    {
        var geocoding = Geocoding(status, "");

        var place = await geocoding.FindPlaceAsync(new Coordinates(45.26, 19.83));

        place.Should().Be(ExternalServiceResult<Place>.Unavailable(ExternalServiceUnavailableReason.Unavailable));
    }

    [Fact]
    public async Task Service_is_asked_for_a_settlement_named_in_serbian_latin_with_the_coordinates_written_with_a_decimal_point()
    {
        var handler = new FakeHttpHandler(HttpStatusCode.OK, """{ "address": { "city": "Novi Sad", "country": "Srbija" } }""");
        var geocoding = Geocoding(handler);
        var previousCulture = CultureInfo.CurrentCulture;
        // Srpska kultura piše decimalni zarez, a Nominatim razume samo decimalnu tačku.
        CultureInfo.CurrentCulture = new CultureInfo("sr-Latn-RS");
        try
        {
            await geocoding.FindPlaceAsync(new Coordinates(45.26, 19.83));
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
        }

        var request = handler.LastRequest!;
        request.RequestUri!.ToString().Should().Be(
            "https://nominatim.openstreetmap.org/reverse?lat=45.26&lon=19.83&format=jsonv2&zoom=12&accept-language=sr-Latn");
        request.Headers.UserAgent.ToString().Should().Be("Explorer/1.0");
    }

    private static IReverseGeocodingService Geocoding(HttpStatusCode status, string body)
    {
        return Geocoding(new FakeHttpHandler(status, body));
    }

    private static IReverseGeocodingService Geocoding(FakeHttpHandler handler)
    {
        var name = NominatimReverseGeocodingService.ServiceName;
        var settings = ExternalServiceTestHost.Settings(name);
        settings[$"ExternalServices:{name}:BaseUrl"] = "https://nominatim.openstreetmap.org/";
        return ExternalServiceTestHost.Client<IReverseGeocodingService, NominatimReverseGeocodingService>(name, settings, handler);
    }
}
