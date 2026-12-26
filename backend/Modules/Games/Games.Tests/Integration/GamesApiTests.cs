using FluentAssertions;
using Games.Contracts;
using Games.Tests.Integration.Seeds;
using Microsoft.Extensions.DependencyInjection;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration;

// Other modules reach Games only through IGamesApi, so the contract is tested the way
// they call it: resolved from the host's container, one call per test.
public class GamesApiTests : BaseIntegrationTest
{
    public GamesApiTests(GamesApiFactory factory) : base(factory) { }

    // The saved total of the second explorer is higher than the XP of their participations.
    [Fact]
    public async Task Another_module_gets_the_total_experience_of_an_explorer_and_every_title_earned_with_it()
    {
        var explorerExperience = ExplorerExperienceSeed.SecondExplorerWithSavedTotal;
        using var scope = Factory.Services.CreateScope();
        var gamesApi = scope.ServiceProvider.GetRequiredService<IGamesApi>();

        var achievements = await gamesApi.GetExplorerAchievementsAsync(explorerExperience.ExplorerId);

        achievements.TotalExperience.Should().Be(explorerExperience.TotalExperience);
        achievements.CurrentTitle.Should().Be("Explorer");
        achievements.EarnedTitles.Should().Equal("Rookie", "Wanderer", "Explorer");
    }

    [Fact]
    public async Task Another_module_sees_a_user_without_any_experience_as_a_rookie()
    {
        using var scope = Factory.Services.CreateScope();
        var gamesApi = scope.ServiceProvider.GetRequiredService<IGamesApi>();

        var achievements = await gamesApi.GetExplorerAchievementsAsync(WellKnownUsers.FifthExplorer);

        achievements.TotalExperience.Should().Be(0);
        achievements.CurrentTitle.Should().Be("Rookie");
        achievements.EarnedTitles.Should().Equal("Rookie");
    }
}
