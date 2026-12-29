using System.Text.Json;
using System.Text.Json.Serialization;
using Identity.Core.GoogleSignIn;
using Identity.Infrastructure;
using Identity.Tests.Integration.Seeds;
using Shared.Tests.Seeds;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Notifications.Contracts;
using Shared.Infrastructure.Email;
using Shared.Tests;
using Xunit;

namespace Identity.Tests.Integration;

public sealed class IdentityApiFactory : ExplorerApiFactory
{
    public FakeEmailSender Emails { get; } = new();
    public FakeNotificationsApi Notifications { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender>(Emails);
            services.RemoveAll<INotificationsApi>();
            services.AddSingleton<INotificationsApi>(Notifications);
            services.RemoveAll<IGoogleCredentialVerifier>();
            services.AddSingleton<IGoogleCredentialVerifier, FakeGoogleCredentialVerifier>();
        });
    }
}

[CollectionDefinition("Integration")]
public sealed class IntegrationCollection : ICollectionFixture<IdentityApiFactory>;

[Collection("Integration")]
public abstract class BaseIntegrationTest
{
    protected static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    protected readonly IdentityApiFactory Factory;

    protected BaseIntegrationTest(IdentityApiFactory factory)
    {
        Factory = factory;
        Factory.Reseed<IdentityModuleDbContext>(
            [.. IdentitySeed.All, .. AdministratorSeed.All, .. GoogleLoginSeed.All, .. SessionSeed.All, .. BanHistorySeed.All]);
        Factory.Emails.Clear();
    }
}
