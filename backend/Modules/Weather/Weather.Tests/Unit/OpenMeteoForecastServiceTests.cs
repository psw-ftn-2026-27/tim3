using System.Globalization;
using System.Net;
using FluentAssertions;
using Shared.Infrastructure.ExternalServices;
using Weather.Contracts;
using Weather.Core;
using Weather.Infrastructure;
using Xunit;

namespace Weather.Tests.Unit;

public class OpenMeteoForecastServiceTests
{
    // 9. decembar 2026. u 08:00 UTC, u Beogradu 09:00.
    private static readonly DateTimeOffset DecemberMorning = new(2026, 12, 9, 8, 0, 0, TimeSpan.Zero);

    // 28. mart 2027. u 00:00 UTC, u Beogradu 01:00, sat pre prelaska na letnje vreme.
    private static readonly DateTimeOffset BeforeSummerTime = new(2027, 3, 28, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Answer_of_the_service_becomes_an_hourly_forecast_for_the_next_168_hours_with_temperature_precipitation_wind_and_condition()
    {
        var time = new FixedTimeProvider(new DateTimeOffset(2026, 12, 9, 8, 5, 0, TimeSpan.Zero));
        var forecasting = Forecasting(OpenMeteoAnswer(DecemberMorning, hours: 168, weatherCode: 61), time);

        var result = await forecasting.FindForecastAsync(new Coordinates(45.26, 19.83));

        result.Outcome.Should().Be(ExternalServiceOutcome.Success);
        var forecast = result.Value!;
        forecast.Source.Should().Be("Open-Meteo.com");
        forecast.RetrievedAt.Should().Be(time.GetUtcNow());
        forecast.RetrievedAt.Offset.Should().Be(TimeSpan.Zero);
        forecast.Hours.Should().HaveCount(168);
        forecast.Hours[0].Should().Be(new HourlyForecast(
            new DateTimeOffset(2026, 12, 9, 9, 0, 0, TimeSpan.FromHours(1)), 4.5, 0.2, 11.3, WeatherCondition.Rain));
        forecast.Hours[0].Time.Offset.Should().Be(TimeSpan.FromHours(1));
        forecast.Hours.Zip(forecast.Hours.Skip(1), (earlier, later) => later.Time - earlier.Time)
            .Should().OnlyContain(gap => gap == TimeSpan.FromHours(1));
    }

    [Fact]
    public async Task Hours_carry_the_offset_of_the_points_time_zone_across_a_change_to_summer_time()
    {
        var forecasting = Forecasting(OpenMeteoAnswer(BeforeSummerTime, hours: 2, weatherCode: 0));

        var result = await forecasting.FindForecastAsync(new Coordinates(44.82, 20.46));

        result.Value!.Hours.Select(hour => LocalTime(hour.Time))
            .Should().Equal("2027-03-28T01:00+01:00", "2027-03-28T03:00+02:00");
    }

    [Theory]
    [InlineData("Mars/Olympus_Mons")]
    [InlineData(null)]
    public async Task Hours_carry_the_offset_the_service_gave_when_the_time_zone_is_not_known(string? timezone)
    {
        var forecasting = Forecasting(OpenMeteoAnswer(BeforeSummerTime, hours: 2, weatherCode: 0, timezone));

        var result = await forecasting.FindForecastAsync(new Coordinates(44.82, 20.46));

        result.Value!.Hours.Select(hour => LocalTime(hour.Time))
            .Should().Equal("2027-03-28T01:00+01:00", "2027-03-28T02:00+01:00");
    }

    [Theory]
    [InlineData(0, WeatherCondition.Clear)]
    [InlineData(1, WeatherCondition.Clear)]
    [InlineData(2, WeatherCondition.PartlyCloudy)]
    [InlineData(3, WeatherCondition.Overcast)]
    [InlineData(45, WeatherCondition.Fog)]
    [InlineData(48, WeatherCondition.Fog)]
    [InlineData(51, WeatherCondition.Drizzle)]
    [InlineData(55, WeatherCondition.Drizzle)]
    [InlineData(56, WeatherCondition.FreezingRain)]
    [InlineData(67, WeatherCondition.FreezingRain)]
    [InlineData(63, WeatherCondition.Rain)]
    [InlineData(82, WeatherCondition.Rain)]
    [InlineData(73, WeatherCondition.Snow)]
    [InlineData(77, WeatherCondition.Snow)]
    [InlineData(86, WeatherCondition.Snow)]
    [InlineData(95, WeatherCondition.Thunderstorm)]
    [InlineData(99, WeatherCondition.Thunderstorm)]
    [InlineData(42, WeatherCondition.Unknown)]
    public async Task Weather_code_of_the_service_becomes_one_of_weathers_own_conditions(int weatherCode, WeatherCondition condition)
    {
        var forecasting = Forecasting(OpenMeteoAnswer(DecemberMorning, hours: 1, weatherCode: weatherCode));

        var result = await forecasting.FindForecastAsync(new Coordinates(45.26, 19.83));

        result.Value!.Hours.Single().Condition.Should().Be(condition);
    }

    [Theory]
    [InlineData("""{ "timezone": "Europe/Belgrade", "utc_offset_seconds": 3600 }""")]
    [InlineData("""{ "timezone": "Europe/Belgrade", "utc_offset_seconds": 3600, "hourly": { "time": [1796803200], "temperature_2m": [4.5], "precipitation": [0.2], "wind_speed_10m": [11.3] } }""")]
    [InlineData("""{ "timezone": "Europe/Belgrade", "utc_offset_seconds": 3600, "hourly": { "time": [1796803200, 1796806800], "temperature_2m": [4.5], "precipitation": [0.2, 0.0], "wind_speed_10m": [11.3, 9.0], "weather_code": [61, 3] } }""")]
    [InlineData("""{ "timezone": "Mars/Olympus_Mons", "utc_offset_seconds": 3601, "hourly": { "time": [1796803200], "temperature_2m": [4.5], "precipitation": [0.2], "wind_speed_10m": [11.3], "weather_code": [61] } }""")]
    public async Task Answer_without_complete_hourly_values_makes_the_service_unavailable(string body)
    {
        var forecasting = Forecasting(body);

        var result = await forecasting.FindForecastAsync(new Coordinates(45.26, 19.83));

        result.Should().Be(ExternalServiceResult<Forecast>.Unavailable(ExternalServiceUnavailableReason.Unavailable));
    }

    [Fact]
    public async Task Service_is_asked_for_the_next_168_hours_as_instants_in_the_points_time_zone_with_the_coordinates_written_with_a_decimal_point()
    {
        var handler = new FakeHttpHandler(HttpStatusCode.OK, OpenMeteoAnswer(DecemberMorning, hours: 1, weatherCode: 0));
        var forecasting = Forecasting(handler);
        var previousCulture = CultureInfo.CurrentCulture;
        // Srpska kultura piše decimalni zarez, a Open-Meteo razume samo decimalnu tačku.
        CultureInfo.CurrentCulture = new CultureInfo("sr-Latn-RS");
        try
        {
            await forecasting.FindForecastAsync(new Coordinates(45.26, 19.83));
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
        }

        handler.LastRequest!.RequestUri!.ToString().Should().Be(
            "https://api.open-meteo.com/v1/forecast?latitude=45.26&longitude=19.83&hourly=temperature_2m,precipitation,wind_speed_10m,weather_code&forecast_hours=168&timezone=auto&timeformat=unixtime");
    }

    // Odgovor Open-Meteo-a za timeformat=unixtime: satnice su Unix sekunde, uz naziv zone tačke i
    // pomak od UTC-a koji važi na početku prognoze, i po jedan niz za svaku veličinu.
    private static string OpenMeteoAnswer(
        DateTimeOffset start, int hours, int weatherCode, string? timezone = "Europe/Belgrade")
    {
        var times = Enumerable.Range(0, hours)
            .Select(hour => start.AddHours(hour).ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture));
        string Repeated(string value) => string.Join(",", Enumerable.Repeat(value, hours));
        var zone = timezone is null ? "null" : $"\"{timezone}\"";

        return $$"""
            {
              "latitude": 45.25, "longitude": 19.83, "utc_offset_seconds": 3600, "timezone": {{zone}},
              "hourly_units": { "time": "unixtime", "temperature_2m": "°C", "precipitation": "mm", "wind_speed_10m": "km/h", "weather_code": "wmo code" },
              "hourly": {
                "time": [{{string.Join(",", times)}}],
                "temperature_2m": [{{Repeated("4.5")}}],
                "precipitation": [{{Repeated("0.2")}}],
                "wind_speed_10m": [{{Repeated("11.3")}}],
                "weather_code": [{{Repeated(weatherCode.ToString(CultureInfo.InvariantCulture))}}]
              }
            }
            """;
    }

    private static string LocalTime(DateTimeOffset time)
    {
        return time.ToString("yyyy-MM-dd'T'HH:mmzzz", CultureInfo.InvariantCulture);
    }

    private static IForecastService Forecasting(string body, TimeProvider? time = null)
    {
        return Forecasting(new FakeHttpHandler(HttpStatusCode.OK, body), time);
    }

    private static IForecastService Forecasting(FakeHttpHandler handler, TimeProvider? time = null)
    {
        var name = OpenMeteoForecastService.ServiceName;
        var settings = ExternalServiceTestHost.Settings(name);
        settings[$"ExternalServices:{name}:BaseUrl"] = "https://api.open-meteo.com/";
        return ExternalServiceTestHost.Client<IForecastService, OpenMeteoForecastService>(name, settings, handler, time);
    }
}
