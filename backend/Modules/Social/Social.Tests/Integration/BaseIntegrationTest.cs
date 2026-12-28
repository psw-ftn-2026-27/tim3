using System.Text.Json;
using System.Text.Json.Serialization;
using Exploration.Contracts;
using Games.Contracts;
using Identity.Infrastructure;
using Identity.Tests.Integration.Seeds;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Recommendations.Contracts;
using Shared.Tests;
using Social.Infrastructure.Persistence;
using Social.Tests.Integration.Seeds;
using Xunit;

namespace Social.Tests.Integration;

public sealed class SocialApiFactory : ExplorerApiFactory
{
    public FakeRecommendationsApi Recommendations { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IExplorationApi>();
            services.AddSingleton<IExplorationApi, FakeExplorationApi>();
            services.RemoveAll<IGamesApi>();
            services.AddSingleton<IGamesApi, FakeGamesApi>();
            services.RemoveAll<IRecommendationsApi>();
            services.AddSingleton<IRecommendationsApi>(Recommendations);
        });
    }
}

[CollectionDefinition("Integration")]
public sealed class IntegrationCollection : ICollectionFixture<SocialApiFactory>;

[Collection("Integration")]
public abstract class BaseIntegrationTest
{
    protected static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    protected readonly SocialApiFactory Factory;

    protected BaseIntegrationTest(SocialApiFactory factory)
    {
        Factory = factory;
        Factory.Reseed<SocialDbContext>(SocialSeed.All);
        Factory.Reseed<IdentityModuleDbContext>(IdentitySeed.All);
    }
}
