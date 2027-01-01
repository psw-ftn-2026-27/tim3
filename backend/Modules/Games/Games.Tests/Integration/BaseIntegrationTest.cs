using System.Text.Json;
using System.Text.Json.Serialization;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Identity.Contracts;
using Maps.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Notifications.Contracts;
using Shared.Tests;
using Social.Contracts;
using Xunit;

namespace Games.Tests.Integration;

public sealed class GamesApiFactory : ExplorerApiFactory
{
    public FakeNotificationsApi Notifications { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IIdentityApi>();
            services.AddSingleton<IIdentityApi, FakeIdentityApi>();
            services.RemoveAll<ISocialApi>();
            services.AddSingleton<ISocialApi, FakeSocialApi>();
            services.RemoveAll<INotificationsApi>();
            services.AddSingleton<INotificationsApi>(Notifications);
        });
    }
}

[CollectionDefinition("Integration")]
public sealed class IntegrationCollection : ICollectionFixture<GamesApiFactory>;

[Collection("Integration")]
public abstract class BaseIntegrationTest
{
    protected static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    protected readonly GamesApiFactory Factory;

    protected BaseIntegrationTest(GamesApiFactory factory)
    {
        Factory = factory;
        Factory.Reseed<GamesDbContext>(GamesSeed.All);
        Factory.Reseed<MapsDbContext>([.. UserPositionSeed.All, .. NeighbourhoodSeed.All]);
        Factory.Notifications.Clear();
    }
}
