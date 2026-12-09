using Shared.Infrastructure.ExternalServices;
using Weather.Contracts;

namespace Weather.Core;

internal sealed class WeatherApi : IWeatherApi
{
    // Dve decimale su oko jednog kilometra, sitnije od ćelije mreže servisa: tačke tako blizu
    // dobijaju istu prognozu, pa i isti unos keša.
    private const int ForecastDecimals = 2;

    private readonly IForecastService _forecastService;
    private readonly IForecastCache _forecastCache;
    private readonly SingleFlight<Coordinates, ExternalServiceResult<Forecast>> _calls;

    public WeatherApi(
        IForecastService forecastService,
        IForecastCache forecastCache,
        SingleFlight<Coordinates, ExternalServiceResult<Forecast>> calls)
    {
        _forecastService = forecastService;
        _forecastCache = forecastCache;
        _calls = calls;
    }

    public async Task<ForecastLookup> FindForecastAsync(double latitude, double longitude)
    {
        // Opseg se proverava na koordinatama kako su poslate, pre zaokruživanja, pa 90.004 ne prolazi kao 90.
        var asked = new Coordinates(latitude, longitude);
        // Servis se pita za zaokružene koordinate, da bi odgovor u kešu važio za ceo svoj ključ.
        var coordinates = new Coordinates(
            Math.Round(asked.Latitude, ForecastDecimals), Math.Round(asked.Longitude, ForecastDecimals));

        var cached = _forecastCache.Find(coordinates);
        if (cached is not null)
        {
            return ForecastLookup.Available(cached);
        }

        // Pozivi za istu tačku koji stignu dok je poziv u toku čekaju taj poziv umesto da prave svoj.
        var result = await _calls.RunOnceAsync(coordinates, () => FindAndStoreAsync(coordinates));
        if (result.Outcome == ExternalServiceOutcome.Success)
        {
            return ForecastLookup.Available(result.Value!);
        }

        // Kad servis ne radi ili je kvota potrošena, vraća se poslednja poznata prognoza, sa vremenom
        // kada je dobijena, pa pozivalac sam vidi koliko je stara. Ishod „nema rezultata“ Open-Meteo
        // za ispravne koordinate ne daje, pa se i on, kao servis bez ključa, vraća kao nedostupan.
        var serviceIsDown = result.Reason is ExternalServiceUnavailableReason.Unavailable
            or ExternalServiceUnavailableReason.QuotaExhausted;
        var lastKnown = serviceIsDown ? _forecastCache.FindLastKnown(coordinates) : null;
        return lastKnown is null ? ForecastLookup.Unavailable() : ForecastLookup.Available(lastKnown);
    }

    // Čuva se samo uspešna prognoza; posle nedostupnog servisa sledeći poziv ponovo pita servis.
    // Upis je deo poziva, pa je prognoza u kešu pre nego što čekajući pozivi dobiju rezultat.
    private async Task<ExternalServiceResult<Forecast>> FindAndStoreAsync(Coordinates coordinates)
    {
        var result = await _forecastService.FindForecastAsync(coordinates);
        if (result.Outcome == ExternalServiceOutcome.Success)
        {
            _forecastCache.Store(coordinates, result.Value!);
        }

        return result;
    }
}
