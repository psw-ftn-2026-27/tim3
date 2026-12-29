using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Shared.Tests;
using Social.Application.ClubChronicle;
using Social.Domain.ChronicleEntries;
using Social.Infrastructure.Persistence;
using Social.Tests.Integration.Seeds;
using Xunit;

namespace Social.Tests.Integration.ClubChronicle;

public class ClubChronicleCommandTests : BaseIntegrationTest
{
    private static readonly DateOnly LastWeek = ChronicleEntryDetails.TodayInSerbia().AddDays(-7);

    public ClubChronicleCommandTests(SocialApiFactory factory) : base(factory) { }

    private static RecordChronicleEntryDto CreateRecordRequest(List<Guid> participantIds) =>
        new("Zimska šetnja", LastWeek, "Dunavski park", "Šetnja kroz zaleđeni park.", ["/api/media/images/zima.jpg"], participantIds, EntryKind.Outing, null);

    private static EditChronicleEntryDto CreateEditRequest() =>
        new("Jesenja šetnja podzemnim galerijama", new DateOnly(2026, 10, 13), "Podzemne galerije", "Obišli smo samo podzemne galerije.",
            [], [WellKnownUsers.ThirdExplorer, WellKnownUsers.FourthExplorer], EntryKind.Outing, null);

    [Fact]
    public async Task Moderator_records_an_outing_and_the_entry_is_saved_with_them_as_the_author()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var club = ClubSeed.WalkersWithAModeratorAMemberAndAFormerMember;
        using var arrangeContext = Factory.CreateContext<SocialDbContext>();
        var entryCountBefore = arrangeContext.ChronicleEntries.Count();

        var response = await client.PostAsJsonAsync($"/api/social/clubs/{club.Id}/chronicle", CreateRecordRequest([WellKnownUsers.ThirdExplorer]));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var createdId = await response.Content.ReadFromJsonAsync<Guid>(JsonOptions);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        assertContext.ChronicleEntries.Count().Should().Be(entryCountBefore + 1);
        var stored = assertContext.ChronicleEntries.Single(entry => entry.Id == createdId);
        stored.ClubId.Should().Be(club.Id);
        stored.AuthorId.Should().Be(WellKnownUsers.SecondExplorer);
        stored.Details.Title.Should().Be("Zimska šetnja");
        stored.Details.ParticipantIds.Should().Equal(WellKnownUsers.ThirdExplorer);
    }

    [Fact]
    public async Task Moderator_records_a_competition_and_its_placement_is_saved_with_it()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var club = ClubSeed.WalkersWithAModeratorAMemberAndAFormerMember;
        var request = new RecordChronicleEntryDto("Zimski orijentiring", LastWeek, "Dunavski park", "Ekipa kluba je pobedila.",
            [], [WellKnownUsers.ThirdExplorer], EntryKind.Competition, Placement.FirstPlace);

        var response = await client.PostAsJsonAsync($"/api/social/clubs/{club.Id}/chronicle", request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var createdId = await response.Content.ReadFromJsonAsync<Guid>(JsonOptions);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        var stored = assertContext.ChronicleEntries.Single(entry => entry.Id == createdId);
        stored.Details.KindAndPlacement.Kind.Should().Be(EntryKind.Competition);
        stored.Details.KindAndPlacement.Placement.Should().Be(Placement.FirstPlace);
    }

    [Fact]
    public async Task Outing_with_a_participant_who_is_not_a_member_is_not_saved()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var club = ClubSeed.WalkersWithAModeratorAMemberAndAFormerMember;
        using var arrangeContext = Factory.CreateContext<SocialDbContext>();
        var entryCountBefore = arrangeContext.ChronicleEntries.Count();

        var response = await client.PostAsJsonAsync($"/api/social/clubs/{club.Id}/chronicle",
            CreateRecordRequest([WellKnownUsers.ThirdExplorer, WellKnownUsers.FourthExplorer]));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        assertContext.ChronicleEntries.Count().Should().Be(entryCountBefore);
    }

    [Fact]
    public async Task Recording_an_outing_without_the_lists_of_images_and_participants_is_rejected_and_saves_nothing()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var club = ClubSeed.WalkersWithAModeratorAMemberAndAFormerMember;
        using var arrangeContext = Factory.CreateContext<SocialDbContext>();
        var entryCountBefore = arrangeContext.ChronicleEntries.Count();

        var response = await client.PostAsJsonAsync($"/api/social/clubs/{club.Id}/chronicle",
            new { title = "Zimska šetnja", outingDate = LastWeek, place = "Dunavski park", description = "Šetnja kroz zaleđeni park." });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        assertContext.ChronicleEntries.Count().Should().Be(entryCountBefore);
    }

    [Fact]
    public async Task Recording_an_outing_in_a_club_that_does_not_exist_saves_nothing()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        using var arrangeContext = Factory.CreateContext<SocialDbContext>();
        var entryCountBefore = arrangeContext.ChronicleEntries.Count();

        var response = await client.PostAsJsonAsync($"/api/social/clubs/{Guid.NewGuid()}/chronicle", CreateRecordRequest([WellKnownUsers.ThirdExplorer]));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        assertContext.ChronicleEntries.Count().Should().Be(entryCountBefore);
    }

    [Fact]
    public async Task Anonymous_user_cannot_record_an_outing()
    {
        var client = Factory.CreateClient();
        var club = ClubSeed.WalkersWithAModeratorAMemberAndAFormerMember;

        var response = await client.PostAsJsonAsync($"/api/social/clubs/{club.Id}/chronicle", CreateRecordRequest([WellKnownUsers.ThirdExplorer]));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_record_an_outing()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var club = ClubSeed.WalkersWithAModeratorAMemberAndAFormerMember;

        var response = await client.PostAsJsonAsync($"/api/social/clubs/{club.Id}/chronicle", CreateRecordRequest([WellKnownUsers.ThirdExplorer]));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Author_edits_the_entry_and_the_new_values_are_saved()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var entry = ChronicleSeed.AutumnWalkByTheModeratorWithAFormerMember;

        var response = await client.PutAsJsonAsync($"/api/social/clubs/{entry.ClubId}/chronicle/{entry.Id}", CreateEditRequest());

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        var stored = assertContext.ChronicleEntries.Single(storedEntry => storedEntry.Id == entry.Id);
        stored.Details.Title.Should().Be("Jesenja šetnja podzemnim galerijama");
        stored.Details.OutingDate.Should().Be(new DateOnly(2026, 10, 13));
        stored.Details.Place.Should().Be("Podzemne galerije");
        stored.Details.Description.Should().Be("Obišli smo samo podzemne galerije.");
        stored.Details.Images.Should().BeEmpty();
    }

    [Fact]
    public async Task Author_turns_a_competition_into_an_outing_and_it_is_saved_as_an_outing_without_a_placement()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var entry = ChronicleSeed.OrienteeringRaceInSecondPlaceByTheModerator;
        var request = new EditChronicleEntryDto(entry.Details.Title, entry.Details.OutingDate, entry.Details.Place, entry.Details.Description,
            entry.Details.Images, entry.Details.ParticipantIds, EntryKind.Outing, null);

        var response = await client.PutAsJsonAsync($"/api/social/clubs/{entry.ClubId}/chronicle/{entry.Id}", request);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        var stored = assertContext.ChronicleEntries.Single(storedEntry => storedEntry.Id == entry.Id);
        stored.Details.KindAndPlacement.Kind.Should().Be(EntryKind.Outing);
        stored.Details.KindAndPlacement.Placement.Should().BeNull();
    }

    [Fact]
    public async Task Editing_someone_elses_entry_leaves_it_unchanged()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var entry = ChronicleSeed.AutumnWalkByTheModeratorWithAFormerMember;

        var response = await client.PutAsJsonAsync($"/api/social/clubs/{entry.ClubId}/chronicle/{entry.Id}", CreateEditRequest());

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        var stored = assertContext.ChronicleEntries.Single(storedEntry => storedEntry.Id == entry.Id);
        stored.Details.Title.Should().Be(entry.Details.Title);
        stored.Details.OutingDate.Should().Be(entry.Details.OutingDate);
    }

    [Fact]
    public async Task Anonymous_user_cannot_edit_an_entry()
    {
        var client = Factory.CreateClient();
        var entry = ChronicleSeed.AutumnWalkByTheModeratorWithAFormerMember;

        var response = await client.PutAsJsonAsync($"/api/social/clubs/{entry.ClubId}/chronicle/{entry.Id}", CreateEditRequest());

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_edit_an_entry()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var entry = ChronicleSeed.AutumnWalkByTheModeratorWithAFormerMember;

        var response = await client.PutAsJsonAsync($"/api/social/clubs/{entry.ClubId}/chronicle/{entry.Id}", CreateEditRequest());

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Author_deletes_the_entry_and_it_no_longer_exists()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var entry = ChronicleSeed.AutumnWalkByTheModeratorWithAFormerMember;

        var response = await client.DeleteAsync($"/api/social/clubs/{entry.ClubId}/chronicle/{entry.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        assertContext.ChronicleEntries.Should().NotContain(storedEntry => storedEntry.Id == entry.Id);
    }

    [Fact]
    public async Task Deleting_someone_elses_entry_keeps_it()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var entry = ChronicleSeed.AutumnWalkByTheModeratorWithAFormerMember;

        var response = await client.DeleteAsync($"/api/social/clubs/{entry.ClubId}/chronicle/{entry.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        assertContext.ChronicleEntries.Should().Contain(storedEntry => storedEntry.Id == entry.Id);
    }

    [Fact]
    public async Task Anonymous_user_cannot_delete_an_entry()
    {
        var client = Factory.CreateClient();
        var entry = ChronicleSeed.AutumnWalkByTheModeratorWithAFormerMember;

        var response = await client.DeleteAsync($"/api/social/clubs/{entry.ClubId}/chronicle/{entry.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_delete_an_entry()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var entry = ChronicleSeed.AutumnWalkByTheModeratorWithAFormerMember;

        var response = await client.DeleteAsync($"/api/social/clubs/{entry.ClubId}/chronicle/{entry.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Former_member_removes_themselves_from_an_entry_and_the_entry_stays_without_them()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.FourthExplorer, "explorer");
        var entry = ChronicleSeed.AutumnWalkByTheModeratorWithAFormerMember;

        var response = await client.DeleteAsync($"/api/social/clubs/{entry.ClubId}/chronicle/{entry.Id}/participants");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        var stored = assertContext.ChronicleEntries.Single(storedEntry => storedEntry.Id == entry.Id);
        stored.Details.ParticipantIds.Should().Equal(WellKnownUsers.ThirdExplorer);
        stored.Details.Title.Should().Be(entry.Details.Title);
    }

    [Fact]
    public async Task User_who_is_not_on_the_entry_cannot_remove_themselves_and_the_entry_stays_unchanged()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var entry = ChronicleSeed.AutumnWalkByTheModeratorWithAFormerMember;

        var response = await client.DeleteAsync($"/api/social/clubs/{entry.ClubId}/chronicle/{entry.Id}/participants");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        var stored = assertContext.ChronicleEntries.Single(storedEntry => storedEntry.Id == entry.Id);
        stored.Details.ParticipantIds.Should().Equal(entry.Details.ParticipantIds);
    }

    [Fact]
    public async Task Removing_oneself_from_an_entry_that_does_not_exist_is_rejected_and_changes_no_entry()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.FourthExplorer, "explorer");
        var entry = ChronicleSeed.AutumnWalkByTheModeratorWithAFormerMember;

        var response = await client.DeleteAsync($"/api/social/clubs/{entry.ClubId}/chronicle/{Guid.NewGuid()}/participants");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        var stored = assertContext.ChronicleEntries.Single(storedEntry => storedEntry.Id == entry.Id);
        stored.Details.ParticipantIds.Should().Equal(entry.Details.ParticipantIds);
    }

    [Fact]
    public async Task Anonymous_user_cannot_remove_themselves_from_an_entry()
    {
        var client = Factory.CreateClient();
        var entry = ChronicleSeed.AutumnWalkByTheModeratorWithAFormerMember;

        var response = await client.DeleteAsync($"/api/social/clubs/{entry.ClubId}/chronicle/{entry.Id}/participants");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_remove_themselves_from_an_entry()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var entry = ChronicleSeed.AutumnWalkByTheModeratorWithAFormerMember;

        var response = await client.DeleteAsync($"/api/social/clubs/{entry.ClubId}/chronicle/{entry.Id}/participants");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task New_story_notifies_its_participants_but_not_its_author()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var club = ClubSeed.WalkersWithAModeratorAMemberAndAFormerMember;
        var participantBefore = await CountUnreadNotificationsAsync(WellKnownUsers.ThirdExplorer);
        var authorBefore = await CountUnreadNotificationsAsync(WellKnownUsers.SecondExplorer);

        var response = await client.PostAsJsonAsync($"/api/social/clubs/{club.Id}/chronicle",
            CreateRecordRequest([WellKnownUsers.ThirdExplorer, WellKnownUsers.SecondExplorer]));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var createdId = await response.Content.ReadFromJsonAsync<Guid>(JsonOptions);
        (await CountUnreadNotificationsAsync(WellKnownUsers.ThirdExplorer)).Should().Be(participantBefore + 1);
        (await CountUnreadNotificationsAsync(WellKnownUsers.SecondExplorer)).Should().Be(authorBefore);
        var newest = await GetLatestNotificationAsync(WellKnownUsers.ThirdExplorer);
        newest.Title.Should().Be("New club story");
        newest.Text.Should().Contain(club.Name);
        newest.Link.Should().Be($"/social/clubs/{club.Id}/chronicle/{createdId}");
    }

    [Fact]
    public async Task Rejected_story_notifies_no_one()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var club = ClubSeed.WalkersWithAModeratorAMemberAndAFormerMember;
        var before = await CountUnreadNotificationsAsync(WellKnownUsers.ThirdExplorer);

        var response = await client.PostAsJsonAsync($"/api/social/clubs/{club.Id}/chronicle",
            CreateRecordRequest([WellKnownUsers.ThirdExplorer, WellKnownUsers.FourthExplorer]));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await CountUnreadNotificationsAsync(WellKnownUsers.ThirdExplorer)).Should().Be(before);
    }
}
