using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.ClubSelecting;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.ClubSelecting;

public class ClubSelectingCommandTests : BaseIntegrationTest
{
    public ClubSelectingCommandTests(GamesApiFactory factory) : base(factory) { }

    private static SelectClubDto Cyclists() => new(ClubStubSeed.Cyclists.ClubId);

    [Fact]
    public async Task Explorer_selects_a_club_and_it_is_saved_with_the_time_of_selection()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PutAsJsonAsync("/api/games/club-selection", Cyclists(), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.ExplorerClubSelections.Single(selection => selection.ExplorerId == WellKnownUsers.Explorer);
        stored.ClubId.Should().Be(ClubStubSeed.Cyclists.ClubId);
        stored.SelectedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task Changing_the_club_after_30_days_changes_the_existing_selection_and_adds_no_new_one()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var seeded = ExplorerClubSelectionSeed.SecondExplorerUnlockedInHikers;

        var response = await client.PutAsJsonAsync("/api/games/club-selection", Cyclists(), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.ExplorerClubSelections.Single(selection => selection.ExplorerId == WellKnownUsers.SecondExplorer);
        stored.Id.Should().Be(seeded.Id);
        stored.ClubId.Should().Be(ClubStubSeed.Cyclists.ClubId);
        stored.SelectedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task Explorer_cannot_select_a_club_they_are_not_a_member_of_and_nothing_is_saved()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var request = new SelectClubDto(ClubStubSeed.RowersWithoutTheExplorer.ClubId);

        var response = await client.PutAsJsonAsync("/api/games/club-selection", request, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.ExplorerClubSelections.Any(selection => selection.ExplorerId == WellKnownUsers.Explorer).Should().BeFalse();
    }

    [Fact]
    public async Task Anonymous_user_cannot_select_a_club()
    {
        var client = Factory.CreateClient();

        var response = await client.PutAsJsonAsync("/api/games/club-selection", Cyclists(), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_select_a_club()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PutAsJsonAsync("/api/games/club-selection", Cyclists(), JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
