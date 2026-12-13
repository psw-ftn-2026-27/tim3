namespace Weather.Contracts;

// Source is the name a page showing the forecast must credit. RetrievedAt is the UTC time the
// forecast came from the service, so a caller can show how old it is. Hours hold one entry per
// hour for the next 168 hours (7 days), starting at the current hour.
public sealed record Forecast(string Source, DateTimeOffset RetrievedAt, IReadOnlyList<HourlyForecast> Hours);
