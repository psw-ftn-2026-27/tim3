using Shared.Domain.Exceptions;

namespace Exploration.Domain.Tours;

// The weather in one hour of a visit. Time is the start of the hour in the local time of the tour's
// place, with the offset that holds at that hour.
public sealed record HourWeather
{
    public DateTimeOffset Time { get; }
    public double TemperatureCelsius { get; }
    public double PrecipitationMillimetres { get; }
    public double WindSpeedKilometresPerHour { get; }
    public WeatherState State { get; }

    public HourWeather(DateTimeOffset time, double temperatureCelsius, double precipitationMillimetres,
        double windSpeedKilometresPerHour, WeatherState state)
    {
        if (precipitationMillimetres < 0)
        {
            throw new DomainException("Precipitation cannot be negative.");
        }
        if (windSpeedKilometresPerHour < 0)
        {
            throw new DomainException("Wind speed cannot be negative.");
        }

        Time = time;
        TemperatureCelsius = temperatureCelsius;
        PrecipitationMillimetres = precipitationMillimetres;
        WindSpeedKilometresPerHour = windSpeedKilometresPerHour;
        State = state;
    }

    public HourQuality Quality => Reasons().Select(QualityOf).DefaultIfEmpty(HourQuality.Good).Max();

    // A condition holds for every severity of its phenomenon. Snowfall is not rain.
    public bool IsRainy => !IsSnowy && HasAnyReason(AssessmentReasonKind.Precipitation, AssessmentReasonKind.HeavyPrecipitation);
    public bool IsStormy => State == WeatherState.Thunderstorm;
    public bool IsSnowy => State == WeatherState.Snow;
    public bool IsHot => HasAnyReason(AssessmentReasonKind.Heat, AssessmentReasonKind.ExtremeHeat);
    public bool IsCold => HasAnyReason(AssessmentReasonKind.Cold, AssessmentReasonKind.ExtremeCold);
    public bool IsWindy => HasAnyReason(AssessmentReasonKind.Wind, AssessmentReasonKind.StrongWind);

    // One phenomenon gives at most one reason, the more severe one; different phenomena
    // each give their own.
    public List<AssessmentReasonKind> Reasons()
    {
        AssessmentReasonKind?[] reasons = [StateReason(), PrecipitationReason(), WindReason(), TemperatureReason()];
        return reasons.OfType<AssessmentReasonKind>().ToList();
    }

    private bool HasAnyReason(params AssessmentReasonKind[] kinds)
    {
        return Reasons().Intersect(kinds).Any();
    }

    private AssessmentReasonKind? StateReason()
    {
        return State switch
        {
            WeatherState.Thunderstorm => AssessmentReasonKind.Thunderstorm,
            WeatherState.FreezingRain => AssessmentReasonKind.FreezingRain,
            WeatherState.Fog => AssessmentReasonKind.Fog,
            WeatherState.Snow => AssessmentReasonKind.Snow,
            WeatherState.Unknown => AssessmentReasonKind.UnknownWeather,
            _ => null
        };
    }

    private AssessmentReasonKind? PrecipitationReason()
    {
        return PrecipitationMillimetres switch
        {
            >= 4 => AssessmentReasonKind.HeavyPrecipitation,
            >= 0.5 => AssessmentReasonKind.Precipitation,
            _ => null
        };
    }

    private AssessmentReasonKind? WindReason()
    {
        return WindSpeedKilometresPerHour switch
        {
            >= 50 => AssessmentReasonKind.StrongWind,
            >= 30 => AssessmentReasonKind.Wind,
            _ => null
        };
    }

    private AssessmentReasonKind? TemperatureReason()
    {
        return TemperatureCelsius switch
        {
            >= 35 => AssessmentReasonKind.ExtremeHeat,
            >= 30 => AssessmentReasonKind.Heat,
            <= -5 => AssessmentReasonKind.ExtremeCold,
            <= 5 => AssessmentReasonKind.Cold,
            _ => null
        };
    }

    private static HourQuality QualityOf(AssessmentReasonKind reason)
    {
        return reason switch
        {
            AssessmentReasonKind.Thunderstorm or AssessmentReasonKind.FreezingRain => HourQuality.Dangerous,
            AssessmentReasonKind.HeavyPrecipitation or AssessmentReasonKind.StrongWind
                or AssessmentReasonKind.ExtremeHeat or AssessmentReasonKind.ExtremeCold => HourQuality.Bad,
            _ => HourQuality.Difficult
        };
    }
}
