using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Shared.Domain;
using Shared.Tests;
using Social.Application.ClubChronicle;
using Social.Domain.ChronicleEntries;
using Social.Tests.Integration.Seeds;
using Xunit;

namespace Social.Tests.Integration.ClubChronicle;

public class ClubChronicleQueryTests : BaseIntegrationTest
{
    public ClubChronicleQueryTests(SocialApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Chronicle_shows_the_seeded_entries_from_the_newest_to_the_oldest_outing_even_to_a_user_who_is_not_a_member()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.FourthExplorer, "explorer");
        var club = ClubSeed.WalkersWithAModeratorAMemberAndAFormerMember;
        var expectedIds = ChronicleSeed.All
            .Where(entry => entry.ClubId == club.Id)
            .OrderByDescending(entry => entry.Details.OutingDate)
            .Select(entry => entry.Id);

        var chronicle = await client.GetFromJsonAsync<PageResult<ChronicleEntryDto>>($"/api/social/clubs/{club.Id}/chronicle", JsonOptions);

        chronicle!.Items.Select(entry => entry.Id).Should().Equal(expectedIds);
    }

    [Fact]
    public async Task Second_page_of_the_chronicle_shows_the_older_outings()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.FourthExplorer, "explorer");
        var club = ClubSeed.WalkersWithAModeratorAMemberAndAFormerMember;
        var expectedIds = ChronicleSeed.All
            .Where(entry => entry.ClubId == club.Id)
            .OrderByDescending(entry => entry.Details.OutingDate)
            .Skip(2)
            .Take(2)
            .Select(entry => entry.Id);

        var chronicle = await client.GetFromJsonAsync<PageResult<ChronicleEntryDto>>($"/api/social/clubs/{club.Id}/chronicle?page=2&pageSize=2", JsonOptions);

        chronicle!.Items.Select(entry => entry.Id).Should().Equal(expectedIds);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(EntryKind.Outing)]
    [InlineData(EntryKind.Competition)]
    public async Task Chronicle_filtered_by_kind_shows_and_counts_only_entries_of_that_kind_and_without_a_filter_all_entries(EntryKind? kind)
    {
        var client = Factory.CreateClientFor(WellKnownUsers.FourthExplorer, "explorer");
        var club = ClubSeed.WalkersWithAModeratorAMemberAndAFormerMember;
        var expectedIds = ChronicleSeed.All
            .Where(entry => entry.ClubId == club.Id && (kind == null || entry.Details.KindAndPlacement.Kind == kind))
            .OrderByDescending(entry => entry.Details.OutingDate)
            .Select(entry => entry.Id)
            .ToList();
        var filter = kind == null ? "" : $"?kind={kind}";

        var chronicle = await client.GetFromJsonAsync<PageResult<ChronicleEntryDto>>($"/api/social/clubs/{club.Id}/chronicle{filter}", JsonOptions);

        chronicle!.Items.Select(entry => entry.Id).Should().Equal(expectedIds);
        chronicle.TotalCount.Should().Be(expectedIds.Count);
    }

    [Fact]
    public async Task Chronicle_of_a_club_that_does_not_exist_is_not_found()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.FourthExplorer, "explorer");

        var response = await client.GetAsync($"/api/social/clubs/{Guid.NewGuid()}/chronicle");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Entry_that_does_not_exist_is_not_found()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var club = ClubSeed.WalkersWithAModeratorAMemberAndAFormerMember;

        var response = await client.GetAsync($"/api/social/clubs/{club.Id}/chronicle/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Entry_for_editing_lists_a_former_member_as_a_participant_with_their_display_name()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var seeded = ChronicleSeed.AutumnWalkByTheModeratorWithAFormerMember;

        var entry = await client.GetFromJsonAsync<ChronicleEntryDto>($"/api/social/clubs/{seeded.ClubId}/chronicle/{seeded.Id}", JsonOptions);

        entry!.Participants.Select(participant => participant.UserId).Should().BeEquivalentTo(seeded.Details.ParticipantIds);
        entry.Participants.Should().Contain(participant => participant.UserId == WellKnownUsers.FourthExplorer
            && participant.DisplayName == "fourth.explorer");
    }

    [Fact]
    public async Task Entry_for_editing_carries_its_kind_and_placement()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var seeded = ChronicleSeed.OrienteeringRaceInSecondPlaceByTheModerator;

        var entry = await client.GetFromJsonAsync<ChronicleEntryDto>($"/api/social/clubs/{seeded.ClubId}/chronicle/{seeded.Id}", JsonOptions);

        entry!.Kind.Should().Be(EntryKind.Competition);
        entry.Placement.Should().Be(Placement.SecondPlace);
    }
}
