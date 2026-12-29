using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Shared.Tests;
using Social.Application.OutingClosing;
using Social.Infrastructure.Persistence;
using Social.Tests.Integration.Seeds;
using Xunit;

namespace Social.Tests.Integration.OutingClosing;

public class OutingClosingCommandTests : BaseIntegrationTest
{
    public OutingClosingCommandTests(SocialApiFactory factory) : base(factory) { }

    private static RecordAttendanceDto CreateAttendanceRequest() =>
        new([WellKnownUsers.SecondExplorer, WellKnownUsers.ThirdExplorer], "Popeli smo se na Stražilovo i obišli Brankov grob.");

    [Fact]
    public async Task Organizer_records_the_attendance_and_one_entry_of_the_outing_is_saved_with_its_title_destination_and_marked_members()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var outing = OutingSeed.WalkersOutingLastWeekAwaitingWrapUp;
        using var arrangeContext = Factory.CreateContext<SocialDbContext>();
        var entryCountBefore = arrangeContext.ChronicleEntries.Count();

        var response = await client.PostAsJsonAsync($"/api/social/clubs/{outing.ClubId}/outings/{outing.Id}/attendance", CreateAttendanceRequest());

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var createdId = await response.Content.ReadFromJsonAsync<Guid>(JsonOptions);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        assertContext.ChronicleEntries.Count().Should().Be(entryCountBefore + 1);
        var stored = assertContext.ChronicleEntries.Single(entry => entry.OutingId == outing.Id);
        stored.Id.Should().Be(createdId);
        stored.ClubId.Should().Be(outing.ClubId);
        stored.AuthorId.Should().Be(WellKnownUsers.Explorer);
        stored.Details.Title.Should().Be(outing.Details.Title);
        stored.Details.OutingDate.Should().Be(outing.Details.DepartureDate);
        stored.Details.Place.Should().Be(outing.Details.Destination);
        stored.Details.ParticipantIds.Should().BeEquivalentTo([WellKnownUsers.SecondExplorer, WellKnownUsers.ThirdExplorer]);
    }

    [Fact]
    public async Task Second_attendance_for_the_same_outing_saves_nothing_and_its_one_entry_stays()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var outing = OutingSeed.WalkersOutingTwoWeeksAgoInTheChronicle;

        var response = await client.PostAsJsonAsync($"/api/social/clubs/{outing.ClubId}/outings/{outing.Id}/attendance", CreateAttendanceRequest());

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        assertContext.ChronicleEntries.Count(entry => entry.OutingId == outing.Id).Should().Be(1);
    }

    [Fact]
    public async Task Anonymous_user_cannot_record_the_attendance()
    {
        var client = Factory.CreateClient();
        var outing = OutingSeed.WalkersOutingLastWeekAwaitingWrapUp;

        var response = await client.PostAsJsonAsync($"/api/social/clubs/{outing.ClubId}/outings/{outing.Id}/attendance", CreateAttendanceRequest());

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_record_the_attendance()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var outing = OutingSeed.WalkersOutingLastWeekAwaitingWrapUp;

        var response = await client.PostAsJsonAsync($"/api/social/clubs/{outing.ClubId}/outings/{outing.Id}/attendance", CreateAttendanceRequest());

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
