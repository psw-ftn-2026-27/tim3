using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.ClubSelecting;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.ClubSelecting;

public class ClubSelectingQueryTests : BaseIntegrationTest
{
    public ClubSelectingQueryTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Explorer_sees_the_selected_club_the_end_of_its_lock_and_the_clubs_they_can_select_now()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var seeded = ExplorerClubSelectionSeed.SecondExplorerUnlockedInHikers;
        var otherClubs = ClubStubSeed.All
            .Where(club => club.MemberIds.Contains(WellKnownUsers.SecondExplorer) && club.ClubId != seeded.ClubId)
            .Select(club => new SelectableClubDto(club.ClubId, club.Name));

        var selection = await client.GetFromJsonAsync<ClubSelectionDto>("/api/games/club-selection", JsonOptions);

        selection!.Selected.Should().Be(
            new SelectedClubDto(seeded.ClubId, ClubStubSeed.Hikers.Name, seeded.LockedUntil, true));
        selection.SelectableClubs.Should().BeEquivalentTo(otherClubs);
    }
}
