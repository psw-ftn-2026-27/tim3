using Exploration.Domain.Tours;
using Weather.Contracts;

namespace Exploration.Application.VisitPlanning;

// Weather answers with its contract types; Exploration's domain works with its own HourWeather, so
// the domain does not depend on Weather's contract.
public static class ForecastTranslation
{
    public static List<HourWeather> ToHourWeather(Forecast forecast)
    {
        return forecast.Hours
            .Select(hour => new HourWeather(hour.Time, hour.TemperatureCelsius, hour.PrecipitationMillimetres,
                hour.WindSpeedKilometresPerHour, ToWeatherState(hour.Condition)))
            .ToList();
    }

    private static WeatherState ToWeatherState(WeatherCondition condition)
    {
        return condition switch
        {
            WeatherCondition.Clear => WeatherState.Clear,
            WeatherCondition.PartlyCloudy => WeatherState.PartlyCloudy,
            WeatherCondition.Overcast => WeatherState.Overcast,
            WeatherCondition.Fog => WeatherState.Fog,
            WeatherCondition.Drizzle => WeatherState.Drizzle,
            WeatherCondition.Rain => WeatherState.Rain,
            WeatherCondition.FreezingRain => WeatherState.FreezingRain,
            WeatherCondition.Snow => WeatherState.Snow,
            WeatherCondition.Thunderstorm => WeatherState.Thunderstorm,
            _ => WeatherState.Unknown
        };
    }
}
