using Shared.Infrastructure.ExternalServices;
using Weather.Contracts;
using Weather.Core;

namespace Weather.Tests.Integration;

public sealed class FakeForecastService : IForecastService
{
    // Prognoza koju lažni servis daje za svaku tačku; vreme kada je dobijena je zadato, da testovi
    // provere da pozivalac dobija baš to vreme.
    public static readonly Forecast Sunny = new(
        "Open-Meteo.com",
        new DateTimeOffset(2026, 12, 9, 8, 0, 0, TimeSpan.Zero),
        [
            new HourlyForecast(
                new DateTimeOffset(2026, 12, 9, 9, 0, 0, TimeSpan.FromHours(1)), 12.5, 0, 8.4, WeatherCondition.Clear),
            new HourlyForecast(
                new DateTimeOffset(2026, 12, 9, 10, 0, 0, TimeSpan.FromHours(1)), 14.0, 0, 9.1, WeatherCondition.PartlyCloudy),
        ]);

    private int _calls;

    // Broj poziva je opterećenje koje bi pravi Open-Meteo video; testovi keša ga porede pre i posle poziva.
    public int Calls => _calls;

    // Pamti koordinate poslednjeg poziva, da testovi provere šta je stiglo do servisa.
    public Coordinates? LastAsked { get; private set; }

    // Kad test ovo postavi, svaki poziv nalazi servis nedostupnim iz tog razloga; BaseIntegrationTest ga vraća na null.
    public ExternalServiceUnavailableReason? DownBecause { get; set; }

    public Task<ExternalServiceResult<Forecast>> FindForecastAsync(Coordinates coordinates)
    {
        Interlocked.Increment(ref _calls);
        LastAsked = coordinates;
        if (DownBecause is not null)
        {
            return Task.FromResult(ExternalServiceResult<Forecast>.Unavailable(DownBecause.Value));
        }

        return Task.FromResult(ExternalServiceResult<Forecast>.Success(Sunny));
    }
}
