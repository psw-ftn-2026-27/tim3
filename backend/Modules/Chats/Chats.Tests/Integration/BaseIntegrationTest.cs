using System.Text.Json;
using System.Text.Json.Serialization;
using Chats.Infrastructure.Persistence;
using Chats.Tests.Integration.Seeds;
using Exploration.Infrastructure.Persistence;
using Identity.Infrastructure;
using Identity.Tests.Integration.Seeds;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Notifications.Core;
using Notifications.Infrastructure.Persistence;
using Shared.Tests;
using Xunit;

namespace Chats.Tests.Integration;

public sealed class ChatsApiFactory : ExplorerApiFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<INotificationDelivery>();
            services.AddSingleton<INotificationDelivery, FakeNotificationDelivery>();
        });
    }
}

[CollectionDefinition("Integration")]
public sealed class IntegrationCollection : ICollectionFixture<ChatsApiFactory>;

[Collection("Integration")]
public abstract class BaseIntegrationTest
{
    protected static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    protected readonly ChatsApiFactory Factory;

    protected BaseIntegrationTest(ChatsApiFactory factory)
    {
        Factory = factory;
        Factory.Reseed<ChatsDbContext>(ChatsSeed.All);
        Factory.Reseed<IdentityModuleDbContext>(IdentitySeed.All);
        Factory.Reseed<ExplorationDbContext>(TourSeed.All);
        Factory.Reseed<NotificationsDbContext>(NotificationPreferenceSeed.All);
    }
}
