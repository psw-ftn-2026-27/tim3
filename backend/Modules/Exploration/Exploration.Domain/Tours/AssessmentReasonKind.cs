namespace Exploration.Domain.Tours;

// Ordered from the most to the least severe, which is also the order a slot lists its reasons in.
public enum AssessmentReasonKind
{
    Thunderstorm,
    FreezingRain,
    HeavyPrecipitation,
    StrongWind,
    ExtremeHeat,
    ExtremeCold,
    Precipitation,
    Wind,
    Heat,
    Cold,
    Fog,
    Snow,
    UnknownWeather
}
