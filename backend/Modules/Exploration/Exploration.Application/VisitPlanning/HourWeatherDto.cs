using Exploration.Domain.Tours;

namespace Exploration.Application.VisitPlanning;

// Time is the start of the hour in the local time of the tour's place, without an offset, like the
// departure.
public sealed record HourWeatherDto(
    DateTime Time,
    double TemperatureCelsius,
    double PrecipitationMillimetres,
    double WindSpeedKilometresPerHour,
    WeatherState State);
