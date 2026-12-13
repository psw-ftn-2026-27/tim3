using System.Net;
using System.Net.Http.Json;
using Administration.Core.CacheAdministration;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Shared.Infrastructure.Caching;
using Shared.Tests;
using Xunit;

namespace Administration.Tests.Integration.CacheAdministration;

public class CacheAdministrationQueryTests : BaseIntegrationTest
{
    public CacheAdministrationQueryTests(AdministrationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Overview_shows_every_registered_cache()
    {
        var registeredNames = Factory.Services.GetServices<NamedCache>().Select(cache => cache.Name).ToList();
        var displayNames = Factory.Services.GetRequiredService<NamedCache<Guid, string>>();
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync("/api/administration/caches");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var overview = await response.Content.ReadFromJsonAsync<List<CacheOverviewDto>>(JsonOptions);
        overview!.Select(cache => cache.Name).Should().BeEquivalentTo(registeredNames)
            .And.Contain(displayNames.Name);
    }

    [Fact]
    public async Task Anonymous_user_cannot_see_the_overview()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync("/api/administration/caches");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Explorer_cannot_see_the_overview()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync("/api/administration/caches");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
