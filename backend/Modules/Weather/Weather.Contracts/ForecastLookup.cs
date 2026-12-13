namespace Weather.Contracts;

// The answer to "what is the weather going to be at these coordinates": a forecast, or the
// forecast service is unavailable right now and no earlier forecast is known. An unavailable
// service is an answer, not an exception, so the calling module never fails only because a
// forecast is missing.
public sealed record ForecastLookup(ForecastLookupStatus Status, Forecast? Forecast)
{
    public static ForecastLookup Available(Forecast forecast)
    {
        return new ForecastLookup(ForecastLookupStatus.Available, forecast);
    }

    public static ForecastLookup Unavailable()
    {
        return new ForecastLookup(ForecastLookupStatus.Unavailable, null);
    }
}
