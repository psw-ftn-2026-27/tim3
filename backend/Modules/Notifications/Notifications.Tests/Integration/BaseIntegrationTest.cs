using System.Text.Json;
using System.Text.Json.Serialization;
using Notifications.Infrastructure.Persistence;
using Notifications.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Notifications.Tests.Integration;

public sealed class NotificationsApiFactory : ExplorerApiFactory;

[CollectionDefinition("Integration")]
public sealed class IntegrationCollection : ICollectionFixture<NotificationsApiFactory>;

[Collection("Integration")]
public abstract class BaseIntegrationTest
{
    protected static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    protected readonly NotificationsApiFactory Factory;

    protected BaseIntegrationTest(NotificationsApiFactory factory)
    {
        Factory = factory;
        Factory.Reseed<NotificationsDbContext>(NotificationsSeed.All);
    }
}
