using Shared.Infrastructure.ExternalServices;
using Weather.Contracts;

namespace Weather.Core;

public interface IForecastService
{
    Task<ExternalServiceResult<Forecast>> FindForecastAsync(Coordinates coordinates);
}
