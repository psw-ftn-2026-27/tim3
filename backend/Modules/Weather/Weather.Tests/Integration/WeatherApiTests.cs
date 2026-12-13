using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Shared.Domain.Exceptions;
using Shared.Infrastructure.Caching;
using Shared.Infrastructure.ExternalServices;
using Weather.Contracts;
using Weather.Core;
using Weather.Infrastructure;
using Xunit;

namespace Weather.Tests.Integration;

// Other modules reach Weather only through IWeatherApi, so the contract is tested the way they call it:
// resolved from the host's container, one call per test.
public class WeatherApiTests : BaseIntegrationTest
{
    public WeatherApiTests(WeatherApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Another_module_gets_the_forecast_with_the_name_of_its_source_and_the_time_it_was_retrieved()
    {
        using var scope = Factory.Services.CreateScope();
        var weatherApi = scope.ServiceProvider.GetRequiredService<IWeatherApi>();

        var lookup = await weatherApi.FindForecastAsync(45.2551, 19.8451);

        lookup.Should().BeEquivalentTo(ForecastLookup.Available(FakeForecastService.Sunny));
    }

    [Fact]
    public async Task Forecast_is_asked_for_at_coordinates_rounded_to_two_decimals()
    {
        using var scope = Factory.Services.CreateScope();
        var weatherApi = scope.ServiceProvider.GetRequiredService<IWeatherApi>();

        await weatherApi.FindForecastAsync(45.2551, 19.8451);

        Forecasting().LastAsked.Should().Be(new Coordinates(45.26, 19.85));
    }

    [Fact]
    public async Task Forecast_asked_for_near_an_earlier_point_arrives_without_asking_the_forecast_service_again()
    {
        using var scope = Factory.Services.CreateScope();
        var weatherApi = scope.ServiceProvider.GetRequiredService<IWeatherApi>();
        await weatherApi.FindForecastAsync(45.2551, 19.8451);
        var callsBefore = Forecasting().Calls;

        var lookup = await weatherApi.FindForecastAsync(45.2560, 19.8460);

        lookup.Should().BeEquivalentTo(ForecastLookup.Available(FakeForecastService.Sunny));
        Forecasting().Calls.Should().Be(callsBefore);
    }

    [Theory]
    [InlineData(90.1, 19.8)]
    [InlineData(90.004, 19.8)]
    [InlineData(45.2, -180.1)]
    public async Task Forecast_is_not_asked_for_at_coordinates_outside_the_allowed_range(double latitude, double longitude)
    {
        using var scope = Factory.Services.CreateScope();
        var weatherApi = scope.ServiceProvider.GetRequiredService<IWeatherApi>();
        var callsBefore = Forecasting().Calls;

        var finding = () => weatherApi.FindForecastAsync(latitude, longitude);

        await finding.Should().ThrowAsync<DomainException>();
        Forecasting().Calls.Should().Be(callsBefore);
    }

    [Theory]
    [InlineData(ExternalServiceUnavailableReason.Unavailable)]
    [InlineData(ExternalServiceUnavailableReason.QuotaExhausted)]
    public async Task Another_module_gets_the_earlier_forecast_with_its_retrieval_time_when_the_forecast_service_cannot_answer(
        ExternalServiceUnavailableReason reason)
    {
        using var scope = Factory.Services.CreateScope();
        var weatherApi = scope.ServiceProvider.GetRequiredService<IWeatherApi>();
        await weatherApi.FindForecastAsync(45.2551, 19.8451);
        FreshCache().Clear();
        Forecasting().DownBecause = reason;

        var lookup = await weatherApi.FindForecastAsync(45.2551, 19.8451);

        lookup.Should().BeEquivalentTo(ForecastLookup.Available(FakeForecastService.Sunny));
    }

    [Fact]
    public async Task Another_module_hears_that_the_forecast_is_unavailable_instead_of_getting_an_error_when_the_forecast_service_is_down_and_no_earlier_forecast_exists()
    {
        using var scope = Factory.Services.CreateScope();
        var weatherApi = scope.ServiceProvider.GetRequiredService<IWeatherApi>();
        Forecasting().DownBecause = ExternalServiceUnavailableReason.Unavailable;

        var lookup = await weatherApi.FindForecastAsync(45.2551, 19.8451);

        lookup.Should().BeEquivalentTo(ForecastLookup.Unavailable());
    }

    [Fact]
    public async Task Another_module_hears_that_the_forecast_is_unavailable_when_the_forecast_service_is_not_configured_even_if_an_earlier_forecast_exists()
    {
        using var scope = Factory.Services.CreateScope();
        var weatherApi = scope.ServiceProvider.GetRequiredService<IWeatherApi>();
        await weatherApi.FindForecastAsync(45.2551, 19.8451);
        FreshCache().Clear();
        Forecasting().DownBecause = ExternalServiceUnavailableReason.NotConfigured;

        var lookup = await weatherApi.FindForecastAsync(45.2551, 19.8451);

        lookup.Should().BeEquivalentTo(ForecastLookup.Unavailable());
    }

    private FakeForecastService Forecasting() =>
        (FakeForecastService)Factory.Services.GetRequiredService<IForecastService>();

    private NamedCache FreshCache() =>
        Factory.Services.GetServices<NamedCache>().Single(cache => cache.Name == ForecastCache.Name);
}
