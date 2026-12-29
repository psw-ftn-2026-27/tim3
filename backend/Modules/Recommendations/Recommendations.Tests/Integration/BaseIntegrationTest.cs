using Exploration.Contracts;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Payment.Contracts;
using Recommendations.Infrastructure.Graph;
using Recommendations.Infrastructure.Persistence;
using Recommendations.Tests.Integration.Seeds;
using Shared.Tests;
using Social.Contracts;
using Xunit;

namespace Recommendations.Tests.Integration;

public sealed class RecommendationsApiFactory : ExplorerApiFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        // The base factory turns the graph off for every module; only these tests turn it on.
        builder.UseSetting("Neo4j:Uri", Neo4jTestSettings.Uri);
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<ISocialApi>();
            services.AddSingleton<ISocialApi, FakeSocialApi>();
            services.RemoveAll<IExplorationApi>();
            services.AddSingleton<IExplorationApi, FakeExplorationApi>();
            services.RemoveAll<IPaymentApi>();
            services.AddSingleton<IPaymentApi, FakePaymentApi>();
            // The tests rebuild the graph themselves; the job would do it at the same time.
            services.Remove(services.Single(service => service.ImplementationType == typeof(GraphRefreshJob)));
        });
    }
}

[CollectionDefinition("Integration")]
public sealed class IntegrationCollection : ICollectionFixture<RecommendationsApiFactory>;

[Collection("Integration")]
public abstract class BaseIntegrationTest
{
    protected readonly RecommendationsApiFactory Factory;

    protected BaseIntegrationTest(RecommendationsApiFactory factory)
    {
        Factory = factory;
        Factory.Reseed<RecommendationsDbContext>(RecommendationsSeed.All);
    }
}
