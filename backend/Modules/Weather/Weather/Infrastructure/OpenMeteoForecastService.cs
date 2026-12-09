using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Shared.Infrastructure.ExternalServices;
using Weather.Contracts;
using Weather.Core;

namespace Weather.Infrastructure;

// The address, the User-Agent, timeouts, the per-second limit and the daily quota of the free
// tier live in ExternalServices:OpenMeteo in Host.Api/appsettings.json; the protected HttpClient
// comes from the shared support. Open-Meteo needs no key.
internal sealed class OpenMeteoForecastService : IForecastService
{
    public const string ServiceName = "OpenMeteo";

    // Uslovi korišćenja Open-Meteo-a traže da prikaz navede izvor („Weather data by Open-Meteo.com“),
    // pa ugovor uz prognozu nosi naziv koji prikaz ispisuje.
    public const string Source = "Open-Meteo.com";

    private readonly HttpClient _http;
    private readonly TimeProvider _time;

    public OpenMeteoForecastService(HttpClient http, TimeProvider time)
    {
        _http = http;
        _time = time;
    }

    public Task<ExternalServiceResult<Forecast>> FindForecastAsync(Coordinates coordinates)
    {
        // Jedinice su podrazumevane (°C, mm, km/h). forecast_hours=168 počinje od tekućeg sata, pa
        // prognoza nosi tačno narednih 7 dana. timeformat=unixtime daje trenutke, a timezone=auto
        // zonu tačke, pa se lokalno vreme sa pomakom računa ovde, za svaki sat posebno.
        var query = string.Create(CultureInfo.InvariantCulture,
            $"v1/forecast?latitude={coordinates.Latitude}&longitude={coordinates.Longitude}&hourly=temperature_2m,precipitation,wind_speed_10m,weather_code&forecast_hours=168&timezone=auto&timeformat=unixtime");

        return ExternalServiceCall.GetAsync(_http, query, ReadForecastAsync);
    }

    private async Task<ExternalServiceResult<Forecast>> ReadForecastAsync(HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();

        // Odgovor bez nekog niza satnica, ili sa nizovima različite dužine, nije prognoza koju
        // servis obećava, pa se računa kao nedostupan servis.
        var body = await response.Content.ReadFromJsonAsync<OpenMeteoResponse>();
        var hourly = body?.Hourly;
        if (body is null || hourly?.Time is null || hourly.Temperature is null || hourly.Precipitation is null
            || hourly.WindSpeed is null || hourly.WeatherCode is null)
        {
            return ExternalServiceResult<Forecast>.Unavailable(ExternalServiceUnavailableReason.Unavailable);
        }

        var count = hourly.Time.Length;
        if (hourly.Temperature.Length != count || hourly.Precipitation.Length != count
            || hourly.WindSpeed.Length != count || hourly.WeatherCode.Length != count)
        {
            return ExternalServiceResult<Forecast>.Unavailable(ExternalServiceUnavailableReason.Unavailable);
        }

        var zone = ZoneOf(body.Timezone);
        var fixedOffset = TimeSpan.FromSeconds(body.UtcOffsetSeconds);
        // Pomak bez zone mora biti u celim minutima i najviše 14 sati, inače ga DateTimeOffset ne prima.
        var offsetIsValid = fixedOffset.Seconds == 0 && Math.Abs(fixedOffset.TotalHours) <= 14;
        if (zone is null && !offsetIsValid)
        {
            return ExternalServiceResult<Forecast>.Unavailable(ExternalServiceUnavailableReason.Unavailable);
        }

        // Open-Meteo vraća jedan niz po veličini, a i-ti element svakog niza pripada i-tom satu.
        var hours = new List<HourlyForecast>();
        for (var i = 0; i < count; i++)
        {
            var instant = DateTimeOffset.FromUnixTimeSeconds(hourly.Time[i]);
            // Zona daje pomak koji važi baš u tom satu, pa prelazak na letnje ili zimsko vreme
            // ne pomera sate; kada zona nije poznata, svaki sat dobija pomak koji je servis vratio.
            var localTime = zone is null ? instant.ToOffset(fixedOffset) : TimeZoneInfo.ConvertTime(instant, zone);
            hours.Add(new HourlyForecast(
                localTime,
                hourly.Temperature[i],
                hourly.Precipitation[i],
                hourly.WindSpeed[i],
                ConditionOf(hourly.WeatherCode[i])));
        }

        return ExternalServiceResult<Forecast>.Success(new Forecast(Source, _time.GetUtcNow(), hours));
    }

    // Open-Meteo vraća IANA naziv zone (Europe/Belgrade), koji .NET prepoznaje i na Windows-u.
    private static TimeZoneInfo? ZoneOf(string? timezone)
    {
        if (timezone is null)
        {
            return null;
        }

        return TimeZoneInfo.TryFindSystemTimeZoneById(timezone, out var zone) ? zone : null;
    }

    // Open-Meteo stanje vremena javlja WMO kodom; ugovor ga prima samo kao sopstveno stanje.
    private static WeatherCondition ConditionOf(int weatherCode)
    {
        return weatherCode switch
        {
            0 or 1 => WeatherCondition.Clear,
            2 => WeatherCondition.PartlyCloudy,
            3 => WeatherCondition.Overcast,
            45 or 48 => WeatherCondition.Fog,
            51 or 53 or 55 => WeatherCondition.Drizzle,
            56 or 57 or 66 or 67 => WeatherCondition.FreezingRain,
            61 or 63 or 65 or 80 or 81 or 82 => WeatherCondition.Rain,
            71 or 73 or 75 or 77 or 85 or 86 => WeatherCondition.Snow,
            95 or 96 or 99 => WeatherCondition.Thunderstorm,
            _ => WeatherCondition.Unknown,
        };
    }

    private sealed record OpenMeteoResponse(
        string? Timezone,
        [property: JsonPropertyName("utc_offset_seconds")] int UtcOffsetSeconds,
        OpenMeteoHourly? Hourly);

    private sealed record OpenMeteoHourly(
        long[]? Time,
        [property: JsonPropertyName("temperature_2m")] double[]? Temperature,
        double[]? Precipitation,
        [property: JsonPropertyName("wind_speed_10m")] double[]? WindSpeed,
        [property: JsonPropertyName("weather_code")] int[]? WeatherCode);
}
