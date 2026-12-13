namespace Weather.Contracts;

// Weather's own set of conditions; a service's codes are translated into it by its adapter.
public enum WeatherCondition
{
    Clear,
    PartlyCloudy,
    Overcast,
    Fog,
    Drizzle,
    Rain,
    FreezingRain,
    Snow,
    Thunderstorm,
    Unknown
}
