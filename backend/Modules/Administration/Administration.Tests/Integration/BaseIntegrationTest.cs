using System.Text.Json;
using System.Text.Json.Serialization;
using Exploration.Contracts;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Payment.Contracts;
using Shared.Tests;
using Social.Contracts;
using Xunit;

namespace Administration.Tests.Integration;

public sealed class AdministrationApiFactory : ExplorerApiFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IPaymentApi>();
            services.AddSingleton<IPaymentApi, FakePaymentApi>();
            services.RemoveAll<IExplorationApi>();
            services.AddSingleton<IExplorationApi, FakeExplorationApi>();
            services.RemoveAll<ISocialApi>();
            services.AddSingleton<ISocialApi, FakeSocialApi>();
        });
    }
}

[CollectionDefinition("Integration")]
public sealed class IntegrationCollection : ICollectionFixture<AdministrationApiFactory>;

[Collection("Integration")]
public abstract class BaseIntegrationTest
{
    protected static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    protected readonly AdministrationApiFactory Factory;

    protected BaseIntegrationTest(AdministrationApiFactory factory)
    {
        Factory = factory;
    }
}
