using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shared.Tests;
using Weather.Core;
using Xunit;

namespace Weather.Tests.Integration;

public sealed class WeatherApiFactory : ExplorerApiFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IForecastService>();
            services.AddSingleton<IForecastService, FakeForecastService>();
        });
    }
}

[CollectionDefinition("Integration")]
public sealed class IntegrationCollection : ICollectionFixture<WeatherApiFactory>;

[Collection("Integration")]
public abstract class BaseIntegrationTest
{
    protected readonly WeatherApiFactory Factory;

    protected BaseIntegrationTest(WeatherApiFactory factory)
    {
        Factory = factory;
        // Weather nema bazu, pa ni Reseed; keševe prazni isto kao Reseed, da nijedan test
        // ne vidi prognozu koju je sačuvao drugi.
        Factory.ClearCaches();
        ((FakeForecastService)Factory.Services.GetRequiredService<IForecastService>()).DownBecause = null;
    }
}
