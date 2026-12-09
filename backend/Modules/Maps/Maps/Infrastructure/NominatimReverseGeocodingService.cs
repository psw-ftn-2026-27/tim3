using System.Globalization;
using System.Net.Http.Json;
using Maps.Contracts;
using Maps.Core;
using Maps.Core.UserPositions;

namespace Maps.Infrastructure;

internal sealed class NominatimReverseGeocodingService : IReverseGeocodingService
{
    private const string BaseAddress = "https://nominatim.openstreetmap.org/";

    private readonly HttpClient _http;

    public NominatimReverseGeocodingService()
        : this(new HttpClientHandler())
    {
    }

    // Jedinični testovi predaju lažni handler sa unapred zadatim odgovorom Nominatima, pa ne idu na mrežu.
    internal NominatimReverseGeocodingService(HttpMessageHandler handler)
    {
        _http = new HttpClient(handler) { BaseAddress = new Uri(BaseAddress), Timeout = TimeSpan.FromSeconds(10) };
        // Nominatim odbija zahteve bez User-Agent zaglavlja koje imenuje aplikaciju.
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("Explorer/1.0");
    }

    public async Task<Place?> FindPlaceAsync(Coordinates coordinates)
    {
        // zoom=12 traži odgovor na nivou naselja, a ne kućnu adresu. Na nivou 10 Nominatim za Novi Sad
        // vraća samo opštinu, bez grada.
        var query = string.Create(CultureInfo.InvariantCulture,
            $"reverse?lat={coordinates.Latitude}&lon={coordinates.Longitude}&format=jsonv2&zoom=12&accept-language=sr-Latn");

        using var response = await _http.GetAsync(query);
        response.EnsureSuccessStatusCode();

        // Kada na tački nema mesta (na primer na moru), Nominatim vraća status 200 i polje error, bez adrese.
        var body = await response.Content.ReadFromJsonAsync<NominatimResponse>();
        var address = body?.Address;
        if (address?.Country is null)
        {
            return null;
        }

        // Nominatim naselje upisuje u jedno od tri polja, zavisno od njegove veličine.
        var city = address.City ?? address.Town ?? address.Village;
        return new Place(city, address.Country);
    }

    private sealed record NominatimResponse(NominatimAddress? Address);

    private sealed record NominatimAddress(string? City, string? Town, string? Village, string? Country);
}
