namespace Weather.Contracts;

// Time is the start of the hour in the local time of the point, with the offset from UTC that
// holds at that hour, so a change between summer and winter time within the 7 days moves no hour.
public sealed record HourlyForecast(
    DateTimeOffset Time,
    double TemperatureCelsius,
    double PrecipitationMillimetres,
    double WindSpeedKilometresPerHour,
    WeatherCondition Condition);
