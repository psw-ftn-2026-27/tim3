using Weather.Contracts;

namespace Weather.Core;

public interface IForecastCache
{
    Forecast? Find(Coordinates coordinates);

    // The forecast the service last gave, kept longer than a fresh one, for when it cannot answer.
    Forecast? FindLastKnown(Coordinates coordinates);

    // Keeps the forecast both as fresh and as the last known one.
    void Store(Coordinates coordinates, Forecast forecast);
}
