using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Exploration.Contracts;
using Games.Contracts;
using Identity.Infrastructure;
using Shared.Tests.Seeds;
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

    // Notifications live in another module, so a test reads them as their recipient does, through its
    // endpoints. Notifications are not reseeded, so a test compares counts with a count read in Arrange.
    protected async Task<int> CountUnreadNotificationsAsync(Guid userId)
    {
        var client = Factory.CreateClientFor(userId, "explorer");
        var body = await client.GetFromJsonAsync<UnreadNotificationCount>("/api/notifications/unread-count", JsonOptions);
        return body!.Count;
    }

    protected async Task<ReceivedNotification> GetLatestNotificationAsync(Guid userId)
    {
        var client = Factory.CreateClientFor(userId, "explorer");
        var page = await client.GetFromJsonAsync<ReceivedNotifications>("/api/notifications?page=1&pageSize=1", JsonOptions);
        return page!.Items[0];
    }

    protected sealed record ReceivedNotification(string Title, string Text, string? Link);
    private sealed record UnreadNotificationCount(int Count);
    private sealed record ReceivedNotifications(List<ReceivedNotification> Items);
}
