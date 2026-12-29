using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Shared.Tests;
using Social.Application.OutingPlanning;
using Social.Domain.ChronicleEntries;
using Social.Domain.Outings;
using Social.Infrastructure.Persistence;
using Social.Tests.Integration.Seeds;
using Xunit;

namespace Social.Tests.Integration.OutingPlanning;

public class OutingPlanningCommandTests : BaseIntegrationTest
{
    private static readonly DateOnly Today = ChronicleEntryDetails.TodayInSerbia();

    public OutingPlanningCommandTests(SocialApiFactory factory) : base(factory) { }

    private static ScheduleOutingDto CreateScheduleRequest() =>
        new("Zimski izlazak", Today.AddDays(3), "Na Trgu slobode", new TimeOnly(10, 0), "Topla odeća", "Manastir Krušedol",
        [
            new ScheduleOutingParcelDto(Today, PuzzleKind.Question, "Koje godine je podignut manastir?", ["1509"]),
            new ScheduleOutingParcelDto(Today.AddDays(1), PuzzleKind.ForeignLanguageMessage, "Monastery", ["manastir"]),
            new ScheduleOutingParcelDto(Today.AddDays(2), PuzzleKind.Riddle, "Ima zvono, a nije bicikl.", ["crkva", "zvonik"])
        ]);

    [Fact]
    public async Task Organizer_schedules_an_outing_and_it_is_saved_with_one_parcel_and_puzzle_for_each_day()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var club = ClubSeed.HistoriansWithAModeratorAMemberAndAPendingRequest;
        using var arrangeContext = Factory.CreateContext<SocialDbContext>();
        var outingCountBefore = arrangeContext.Outings.Count();

        var response = await client.PostAsJsonAsync($"/api/social/clubs/{club.Id}/outings", CreateScheduleRequest());

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var createdId = await response.Content.ReadFromJsonAsync<Guid>(JsonOptions);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        assertContext.Outings.Count().Should().Be(outingCountBefore + 1);
        var stored = assertContext.Outings.Single(outing => outing.Id == createdId);
        stored.ClubId.Should().Be(club.Id);
        stored.OrganizerId.Should().Be(WellKnownUsers.ThirdExplorer);
        stored.IsCancelled.Should().BeFalse();
        stored.Details.Destination.Should().Be("Manastir Krušedol");
        stored.Parcels.Select(parcel => parcel.Day).Should().Equal(Today, Today.AddDays(1), Today.AddDays(2));
        stored.Parcels.Select(parcel => parcel.Puzzle.Kind)
            .Should().Equal(PuzzleKind.Question, PuzzleKind.ForeignLanguageMessage, PuzzleKind.Riddle);
        stored.Parcels[2].Puzzle.AcceptedAnswers.Should().Equal("crkva", "zvonik");
    }

    [Fact]
    public async Task Scheduling_while_the_club_has_a_scheduled_outing_saves_nothing_and_names_its_departure_date()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var scheduledOuting = OutingSeed.WalkersOutingInThreeDays;
        using var arrangeContext = Factory.CreateContext<SocialDbContext>();
        var outingCountBefore = arrangeContext.Outings.Count();

        var response = await client.PostAsJsonAsync($"/api/social/clubs/{scheduledOuting.ClubId}/outings", CreateScheduleRequest());

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var body = await response.Content.ReadAsStringAsync();
        body.Should().Contain(scheduledOuting.Details.DepartureDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        assertContext.Outings.Count().Should().Be(outingCountBefore);
    }

    [Fact]
    public async Task Anonymous_user_cannot_schedule_an_outing()
    {
        var client = Factory.CreateClient();
        var club = ClubSeed.HistoriansWithAModeratorAMemberAndAPendingRequest;

        var response = await client.PostAsJsonAsync($"/api/social/clubs/{club.Id}/outings", CreateScheduleRequest());

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_schedule_an_outing()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var club = ClubSeed.HistoriansWithAModeratorAMemberAndAPendingRequest;

        var response = await client.PostAsJsonAsync($"/api/social/clubs/{club.Id}/outings", CreateScheduleRequest());

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Organizer_cancels_the_outing_and_it_is_saved_as_cancelled()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var outing = OutingSeed.WalkersOutingInThreeDays;

        var response = await client.PostAsync($"/api/social/clubs/{outing.ClubId}/outings/{outing.Id}/cancel", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        assertContext.Outings.Single(stored => stored.Id == outing.Id).IsCancelled.Should().BeTrue();
    }

    [Fact]
    public async Task Cancelling_an_outing_of_another_club_is_rejected_as_a_missing_outing()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var otherClub = ClubSeed.HistoriansWithAModeratorAMemberAndAPendingRequest;
        var outing = OutingSeed.WalkersOutingInThreeDays;

        var response = await client.PostAsync($"/api/social/clubs/{otherClub.Id}/outings/{outing.Id}/cancel", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        assertContext.Outings.Single(stored => stored.Id == outing.Id).IsCancelled.Should().BeFalse();
    }

    [Fact]
    public async Task Anonymous_user_cannot_cancel_an_outing()
    {
        var client = Factory.CreateClient();
        var outing = OutingSeed.WalkersOutingInThreeDays;

        var response = await client.PostAsync($"/api/social/clubs/{outing.ClubId}/outings/{outing.Id}/cancel", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_cancel_an_outing()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var outing = OutingSeed.WalkersOutingInThreeDays;

        var response = await client.PostAsync($"/api/social/clubs/{outing.ClubId}/outings/{outing.Id}/cancel", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Scheduled_outing_notifies_every_member_but_the_organizer_without_naming_the_destination()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var club = ClubSeed.HistoriansWithAModeratorAMemberAndAPendingRequest;
        var ownerBefore = await CountUnreadNotificationsAsync(WellKnownUsers.SecondExplorer);
        var memberBefore = await CountUnreadNotificationsAsync(WellKnownUsers.FourthExplorer);
        var organizerBefore = await CountUnreadNotificationsAsync(WellKnownUsers.ThirdExplorer);

        var response = await client.PostAsJsonAsync($"/api/social/clubs/{club.Id}/outings", CreateScheduleRequest());

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await CountUnreadNotificationsAsync(WellKnownUsers.SecondExplorer)).Should().Be(ownerBefore + 1);
        (await CountUnreadNotificationsAsync(WellKnownUsers.FourthExplorer)).Should().Be(memberBefore + 1);
        (await CountUnreadNotificationsAsync(WellKnownUsers.ThirdExplorer)).Should().Be(organizerBefore);
        var newest = await GetLatestNotificationAsync(WellKnownUsers.FourthExplorer);
        newest.Title.Should().Be("Your first gift is waiting");
        newest.Text.Should().Contain(club.Name).And.NotContain(CreateScheduleRequest().Destination);
        newest.Link.Should().Be($"/social/clubs/{club.Id}");
    }

    [Fact]
    public async Task Rejected_scheduling_notifies_no_one()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var scheduledOuting = OutingSeed.WalkersOutingInThreeDays;
        var before = await CountUnreadNotificationsAsync(WellKnownUsers.ThirdExplorer);

        var response = await client.PostAsJsonAsync($"/api/social/clubs/{scheduledOuting.ClubId}/outings", CreateScheduleRequest());

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await CountUnreadNotificationsAsync(WellKnownUsers.ThirdExplorer)).Should().Be(before);
    }

    [Fact]
    public async Task Cancelled_outing_notifies_the_members_but_neither_the_organizer_nor_the_user_who_cancelled_it()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var outing = OutingSeed.WalkersOutingInThreeDays;
        var memberBefore = await CountUnreadNotificationsAsync(WellKnownUsers.ThirdExplorer);
        var organizerBefore = await CountUnreadNotificationsAsync(WellKnownUsers.Explorer);
        var cancellingBefore = await CountUnreadNotificationsAsync(WellKnownUsers.SecondExplorer);

        var response = await client.PostAsync($"/api/social/clubs/{outing.ClubId}/outings/{outing.Id}/cancel", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await CountUnreadNotificationsAsync(WellKnownUsers.ThirdExplorer)).Should().Be(memberBefore + 1);
        (await CountUnreadNotificationsAsync(WellKnownUsers.Explorer)).Should().Be(organizerBefore);
        (await CountUnreadNotificationsAsync(WellKnownUsers.SecondExplorer)).Should().Be(cancellingBefore);
        var newest = await GetLatestNotificationAsync(WellKnownUsers.ThirdExplorer);
        newest.Title.Should().Be("Outing cancelled");
        newest.Text.Should().NotContain(outing.Details.Destination);
        newest.Link.Should().Be($"/social/clubs/{outing.ClubId}");
    }

    [Fact]
    public async Task Rejected_cancellation_notifies_no_one()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var otherClub = ClubSeed.HistoriansWithAModeratorAMemberAndAPendingRequest;
        var outing = OutingSeed.WalkersOutingInThreeDays;
        var before = await CountUnreadNotificationsAsync(WellKnownUsers.ThirdExplorer);

        var response = await client.PostAsync($"/api/social/clubs/{otherClub.Id}/outings/{outing.Id}/cancel", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await CountUnreadNotificationsAsync(WellKnownUsers.ThirdExplorer)).Should().Be(before);
    }
}
