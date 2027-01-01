using System.Text.Json;
using System.Text.Json.Serialization;
using Exploration.Infrastructure.Persistence;
using Exploration.Tests.Integration.Seeds;
using Maps.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Recommendations.Contracts;
using Shared.Tests;
using Weather.Contracts;
using Xunit;
using PaymentUnitOfWork = Payment.Application.IUnitOfWork;

namespace Exploration.Tests.Integration;

public sealed class ExplorationApiFactory : ExplorerApiFactory
{
    public FakeRecommendationsApi Recommendations { get; } = new();
    public FakeWeatherApi Weather { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureTestServices(services =>
        {
            // Reuse the Payment context for seeds and assertions without exposing its concrete type.
            services.AddScoped<DbContext>(provider => (DbContext)provider.GetRequiredService<PaymentUnitOfWork>());
            services.RemoveAll<IRecommendationsApi>();
            services.AddSingleton<IRecommendationsApi>(Recommendations);
            services.RemoveAll<IWeatherApi>();
            services.AddSingleton<IWeatherApi>(Weather);
        });
    }
}

[CollectionDefinition("Integration")]
public sealed class IntegrationCollection : ICollectionFixture<ExplorationApiFactory>;

[Collection("Integration")]
public abstract class BaseIntegrationTest
{
    protected static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    protected readonly ExplorationApiFactory Factory;

    protected BaseIntegrationTest(ExplorationApiFactory factory)
    {
        Factory = factory;
        Factory.Reseed<ExplorationDbContext>(ExplorationSeed.All);
        Factory.Reseed<DbContext>([.. ProductSeed.All, .. TourPurchaseTokenSeed.All, .. TrialSeed.All, .. SubscriptionSeed.All]);
        Factory.Reseed<MapsDbContext>(UserPositionSeed.All);
    }
}
