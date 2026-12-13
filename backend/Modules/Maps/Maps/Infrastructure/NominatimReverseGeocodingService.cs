using System.Globalization;
using System.Net.Http.Json;
using Maps.Contracts;
using Maps.Core;
using Maps.Core.UserPositions;
using Shared.Infrastructure.ExternalServices;

namespace Maps.Infrastructure;

// The address, the User-Agent naming the application (Nominatim refuses requests without one),
// timeouts and the limit of one request per second live in ExternalServices:Nominatim in
// Host.Api/appsettings.json; the protected HttpClient comes from the shared support.
internal sealed class NominatimReverseGeocodingService : IReverseGeocodingService
{
    public const string ServiceName = "Nominatim";

    private readonly HttpClient _http;

    public NominatimReverseGeocodingService(HttpClient http)
    {
        _http = http;
    }

    public Task<ExternalServiceResult<Place>> FindPlaceAsync(Coordinates coordinates)
    {
        // zoom=12 traži odgovor na nivou naselja, a ne kućnu adresu. Na nivou 10 Nominatim za Novi Sad
        // vraća samo opštinu, bez grada.
        var query = string.Create(CultureInfo.InvariantCulture,
            $"reverse?lat={coordinates.Latitude}&lon={coordinates.Longitude}&format=jsonv2&zoom=12&accept-language=sr-Latn");

        return ExternalServiceCall.GetAsync(_http, query, ReadPlaceAsync);
    }

    private static async Task<ExternalServiceResult<Place>> ReadPlaceAsync(HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();

        // Kada na tački nema mesta (na primer na moru), Nominatim vraća status 200 i polje error, bez adrese.
        var body = await response.Content.ReadFromJsonAsync<NominatimResponse>();
        var address = body?.Address;
        if (address?.Country is null)
        {
            return ExternalServiceResult<Place>.NoResult();
        }

        // Nominatim naselje upisuje u jedno od tri polja, zavisno od njegove veličine.
        var city = address.City ?? address.Town ?? address.Village;
        return ExternalServiceResult<Place>.Success(new Place(city, address.Country));
    }

    private sealed record NominatimResponse(NominatimAddress? Address);

    private sealed record NominatimAddress(string? City, string? Town, string? Village, string? Country);
}
