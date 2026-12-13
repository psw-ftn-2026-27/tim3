using System.Net;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Shared.Infrastructure.Caching;
using Shared.Tests;
using Xunit;

namespace Administration.Tests.Integration.CacheAdministration;

public class CacheAdministrationCommandTests : BaseIntegrationTest
{
    public CacheAdministrationCommandTests(AdministrationApiFactory factory) : base(factory) { }

    private NamedCache<Guid, string> DisplayNames() =>
        Factory.Services.GetRequiredService<NamedCache<Guid, string>>();

    private NamedCache OtherCacheThan(NamedCache cache) =>
        Factory.Services.GetServices<NamedCache>().First(other => other.Name != cache.Name);

    private static void StoreEntries(NamedCache<Guid, string> cache)
    {
        cache.Store(Guid.NewGuid(), "explorer");
        cache.Store(Guid.NewGuid(), "second.explorer");
    }

    [Fact]
    public async Task Administrator_clears_a_cache_and_it_has_no_entries()
    {
        var displayNames = DisplayNames();
        StoreEntries(displayNames);
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.DeleteAsync($"/api/administration/caches/{displayNames.Name}/entries");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        displayNames.EntryCount.Should().Be(0);
    }

    [Fact]
    public async Task Clearing_one_cache_leaves_the_entries_of_the_other_caches()
    {
        var displayNames = DisplayNames();
        StoreEntries(displayNames);
        var entriesBefore = displayNames.EntryCount;
        var otherCache = OtherCacheThan(displayNames);
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.DeleteAsync($"/api/administration/caches/{otherCache.Name}/entries");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        displayNames.EntryCount.Should().Be(entriesBefore);
    }

    [Fact]
    public async Task Clearing_a_cache_that_does_not_exist_reports_that_it_does_not_exist_and_clears_nothing()
    {
        var displayNames = DisplayNames();
        StoreEntries(displayNames);
        var entriesBefore = displayNames.EntryCount;
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.DeleteAsync("/api/administration/caches/UnknownCache/entries");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        displayNames.EntryCount.Should().Be(entriesBefore);
    }

    [Fact]
    public async Task Anonymous_user_cannot_clear_a_cache()
    {
        var client = Factory.CreateClient();

        var response = await client.DeleteAsync($"/api/administration/caches/{DisplayNames().Name}/entries");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Explorer_cannot_clear_a_cache()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.DeleteAsync($"/api/administration/caches/{DisplayNames().Name}/entries");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
