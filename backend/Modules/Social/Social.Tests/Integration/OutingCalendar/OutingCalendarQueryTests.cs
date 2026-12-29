using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Shared.Tests;
using Social.Application.OutingCalendar;
using Social.Tests.Integration.Seeds;
using Xunit;

namespace Social.Tests.Integration.OutingCalendar;

public class OutingCalendarQueryTests : BaseIntegrationTest
{
    public OutingCalendarQueryTests(SocialApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Calendar_does_not_offer_the_invitation_after_it_was_dismissed_today()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var outing = OutingSeed.WalkersOutingInThreeDays;

        var calendar = await client.GetFromJsonAsync<ClubCalendarDto>($"/api/social/clubs/{outing.ClubId}/outings/calendar", JsonOptions);

        calendar!.Calendar!.ShowsInvitation.Should().BeFalse();
    }

    [Fact]
    public async Task Organizer_sees_the_calendar_but_cannot_solve_its_gifts()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var outing = OutingSeed.WalkersOutingInThreeDays;

        var calendar = await client.GetFromJsonAsync<ClubCalendarDto>($"/api/social/clubs/{outing.ClubId}/outings/calendar", JsonOptions);

        calendar!.Calendar!.OutingId.Should().Be(outing.Id);
        calendar.Calendar.CanSolve.Should().BeFalse();
    }

    [Fact]
    public async Task Calendar_offers_the_invitation_to_a_member_without_a_participation()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var outing = OutingSeed.WalkersOutingInThreeDays;

        var calendar = await client.GetFromJsonAsync<ClubCalendarDto>($"/api/social/clubs/{outing.ClubId}/outings/calendar", JsonOptions);

        calendar!.Calendar!.ShowsInvitation.Should().BeTrue();
    }

    [Fact]
    public async Task Locked_parcels_have_no_content_and_neither_the_accepted_answers_nor_the_destination_are_sent_before_departure()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var outing = OutingSeed.WalkersOutingInThreeDays;

        var response = await client.GetAsync($"/api/social/clubs/{outing.ClubId}/outings/calendar");

        var body = await response.Content.ReadAsStringAsync();
        body.Should().NotContain("Vrdni").And.NotContain("dvanaest").And.NotContain("kula")
            .And.NotContain(outing.Parcels[1].Puzzle.Text).And.NotContain(outing.Parcels[2].Puzzle.Text);
        var calendar = (await response.Content.ReadFromJsonAsync<ClubCalendarDto>(JsonOptions))!.Calendar!;
        calendar.OutingId.Should().Be(outing.Id);
        calendar.Destination.Should().BeNull();
        calendar.Parcels.Select(parcel => parcel.Day).Should().Equal(outing.Parcels.Select(parcel => parcel.Day));
        calendar.Parcels.Select(parcel => parcel.State).Should().Equal(ParcelState.Today, ParcelState.Locked, ParcelState.Locked);
        calendar.Parcels[0].Kind.Should().Be(outing.Parcels[0].Puzzle.Kind);
        calendar.Parcels[0].Text.Should().Be(outing.Parcels[0].Puzzle.Text);
        calendar.Parcels.Skip(1).Should().OnlyContain(parcel => parcel.Kind == null && parcel.Text == null);
    }

    [Fact]
    public async Task Calendar_on_the_departure_day_contains_the_destination()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.FourthExplorer, "explorer");
        var outing = OutingSeed.CyclistsOutingDepartingToday;

        var calendar = await client.GetFromJsonAsync<ClubCalendarDto>($"/api/social/clubs/{outing.ClubId}/outings/calendar", JsonOptions);

        calendar!.Calendar!.OutingId.Should().Be(outing.Id);
        calendar.Calendar.Destination.Should().Be(outing.Details.Destination);
    }

    [Fact]
    public async Task Calendar_is_empty_for_a_user_who_is_not_a_member()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.FifthExplorer, "explorer");
        var outing = OutingSeed.WalkersOutingInThreeDays;

        var calendar = await client.GetFromJsonAsync<ClubCalendarDto>($"/api/social/clubs/{outing.ClubId}/outings/calendar", JsonOptions);

        calendar!.Calendar.Should().BeNull();
    }

    [Fact]
    public async Task Calendar_is_empty_for_a_club_without_a_scheduled_outing()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.FourthExplorer, "explorer");
        var club = ClubSeed.HistoriansWithAModeratorAMemberAndAPendingRequest;

        var calendar = await client.GetFromJsonAsync<ClubCalendarDto>($"/api/social/clubs/{club.Id}/outings/calendar", JsonOptions);

        calendar!.Calendar.Should().BeNull();
    }

    [Fact]
    public async Task Calendar_of_a_club_that_does_not_exist_is_not_found()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.FourthExplorer, "explorer");

        var response = await client.GetAsync($"/api/social/clubs/{Guid.NewGuid()}/outings/calendar");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Gift_of_a_past_day_that_was_never_opened_is_shown_as_past()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.FourthExplorer, "explorer");
        var outing = OutingSeed.CyclistsOutingDepartingToday;

        var calendar = await client.GetFromJsonAsync<ClubCalendarDto>($"/api/social/clubs/{outing.ClubId}/outings/calendar", JsonOptions);

        calendar!.Calendar!.Parcels.Should().OnlyContain(parcel => parcel.State == ParcelState.Past && !parcel.IsOpened);
    }
}
