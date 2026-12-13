using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shared.Infrastructure.Caching;
using Xunit;

namespace Maps.Tests.Unit;

public class LastKnownCacheSettingsTests
{
    [Theory]
    [InlineData("1.00:00:00")]
    [InlineData("12:00:00")]
    public void Cache_of_last_known_answers_that_does_not_outlive_the_fresh_cache_stops_the_server_at_startup(
        string lastKnownLifetime)
    {
        var configuration = Settings(lastKnownLifetime);

        var registering = () => new ServiceCollection()
            .AddLastKnownCache<string, string>(configuration, "RoutesLastKnown", "Routes");

        registering.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Cache_of_last_known_answers_that_outlives_the_fresh_cache_is_registered()
    {
        var configuration = Settings("7.00:00:00");

        var services = new ServiceCollection()
            .AddLastKnownCache<string, string>(configuration, "RoutesLastKnown", "Routes")
            .BuildServiceProvider();

        services.GetRequiredService<NamedCache<string, LastKnown<string>>>().Name.Should().Be("RoutesLastKnown");
    }

    private static IConfiguration Settings(string lastKnownLifetime)
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Caching:Routes:EntryLifetime"] = "1.00:00:00",
                ["Caching:Routes:MaxEntries"] = "10",
                ["Caching:RoutesLastKnown:EntryLifetime"] = lastKnownLifetime,
                ["Caching:RoutesLastKnown:MaxEntries"] = "10"
            })
            .Build();
    }
}
