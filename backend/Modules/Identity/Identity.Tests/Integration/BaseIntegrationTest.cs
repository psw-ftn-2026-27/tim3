using Identity.Infrastructure;
using Identity.Tests.Integration.Seeds;
using Shared.Tests.Seeds;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shared.Infrastructure.Email;
using Shared.Tests;
using Xunit;

namespace Identity.Tests.Integration;

public sealed class IdentityApiFactory : ExplorerApiFactory
{
    public FakeEmailSender Emails { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender>(Emails);
        });
    }
}

[CollectionDefinition("Integration")]
public sealed class IntegrationCollection : ICollectionFixture<IdentityApiFactory>;

[Collection("Integration")]
public abstract class BaseIntegrationTest
{
    protected readonly IdentityApiFactory Factory;

    protected BaseIntegrationTest(IdentityApiFactory factory)
    {
        Factory = factory;
        Factory.Reseed<IdentityModuleDbContext>([.. IdentitySeed.All, .. SessionSeed.All]);
        Factory.Emails.Clear();
    }
}
