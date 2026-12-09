using System.Diagnostics.CodeAnalysis;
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

        // Odgovor bez zone koju umemo da primenimo, ili bez potpunih nizova satnica, nije prognoza
        // koju servis obećava, pa se računa kao nedostupan servis.
        var body = await response.Content.ReadFromJsonAsync<OpenMeteoResponse>();
        var zone = body is null ? null : ZoneOf(body);
        var hours = body is null || zone is null ? null : HoursOf(body.Hourly, zone);
        if (hours is null)
        {
            return ExternalServiceResult<Forecast>.Unavailable(ExternalServiceUnavailableReason.Unavailable);
        }

        return ExternalServiceResult<Forecast>.Success(new Forecast(Source, _time.GetUtcNow(), hours));
    }

    // Zona tačke: Open-Meteo vraća IANA naziv (Europe/Belgrade), koji .NET prepoznaje i na Windows-u.
    // Kada naziv nije poznat, zona sa stalnim pomakom koji je servis vratio; on mora biti u celim
    // minutima i najviše 14 sati, inače ga DateTimeOffset ne prima.
    private static TimeZoneInfo? ZoneOf(OpenMeteoResponse body)
    {
        if (body.Timezone is not null && TimeZoneInfo.TryFindSystemTimeZoneById(body.Timezone, out var named))
        {
            return named;
        }

        var offset = TimeSpan.FromSeconds(body.UtcOffsetSeconds);
        if (offset.Seconds != 0 || Math.Abs(offset.TotalHours) > 14)
        {
            return null;
        }
        return TimeZoneInfo.CreateCustomTimeZone(body.UtcOffsetSeconds.ToString(CultureInfo.InvariantCulture), offset, null, null);
    }

    // Open-Meteo vraća jedan niz po veličini, a i-ti element svakog niza pripada i-tom satu.
    // Zona daje pomak koji važi baš u tom satu, pa prelazak na letnje ili zimsko vreme ne pomera sate.
    private static List<HourlyForecast>? HoursOf(OpenMeteoHourly? hourly, TimeZoneInfo zone)
    {
        if (hourly is null || !hourly.IsComplete)
        {
            return null;
        }

        var hours = new List<HourlyForecast>();
        for (var i = 0; i < hourly.Time.Length; i++)
        {
            hours.Add(new HourlyForecast(
                TimeZoneInfo.ConvertTime(DateTimeOffset.FromUnixTimeSeconds(hourly.Time[i]), zone),
                hourly.Temperature[i],
                hourly.Precipitation[i],
                hourly.WindSpeed[i],
                ConditionOf(hourly.WeatherCode[i])));
        }
        return hours;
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
        [property: JsonPropertyName("weather_code")] int[]? WeatherCode)
    {
        // Svi nizovi postoje i iste su dužine, pa svaki sat ima sve četiri vrednosti.
        [MemberNotNullWhen(true, nameof(Time), nameof(Temperature), nameof(Precipitation), nameof(WindSpeed), nameof(WeatherCode))]
        public bool IsComplete =>
            Time is not null && Temperature is not null && Precipitation is not null
            && WindSpeed is not null && WeatherCode is not null
            && Temperature.Length == Time.Length && Precipitation.Length == Time.Length
            && WindSpeed.Length == Time.Length && WeatherCode.Length == Time.Length;
    }
}
