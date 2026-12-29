using System.Net.Http.Json;
using FluentAssertions;
using Shared.Tests;
using Social.Application.OutingPlanning;
using Social.Tests.Integration.Seeds;
using Xunit;

namespace Social.Tests.Integration.OutingPlanning;

public class OutingPlanningQueryTests : BaseIntegrationTest
{
    public OutingPlanningQueryTests(SocialApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Member_gets_the_announcement_of_the_scheduled_outing_without_the_destination_and_the_accepted_answers()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var outing = OutingSeed.WalkersOutingInThreeDays;

        var response = await client.GetAsync($"/api/social/clubs/{outing.ClubId}/outings/scheduled");

        var body = await response.Content.ReadAsStringAsync();
        body.Should().NotContain("Vrdni").And.NotContain("dvanaest").And.NotContain("kula");
        var scheduled = await response.Content.ReadFromJsonAsync<ScheduledOutingDto>(JsonOptions);
        scheduled!.Announcement!.Id.Should().Be(outing.Id);
        scheduled.Announcement.Title.Should().Be(outing.Details.Title);
        scheduled.Announcement.DepartureDate.Should().Be(outing.Details.DepartureDate);
        scheduled.Announcement.MeetingPlace.Should().Be(outing.Details.MeetingPlace);
        scheduled.Announcement.GatheringTime.Should().Be(outing.Details.GatheringTime);
        scheduled.Announcement.WhatToBring.Should().Be(outing.Details.WhatToBring);
    }

    [Fact]
    public async Task Announcement_is_empty_for_a_club_without_a_scheduled_outing()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.FourthExplorer, "explorer");
        var club = ClubSeed.HistoriansWithAModeratorAMemberAndAPendingRequest;

        var scheduled = await client.GetFromJsonAsync<ScheduledOutingDto>($"/api/social/clubs/{club.Id}/outings/scheduled", JsonOptions);

        scheduled!.Announcement.Should().BeNull();
    }

    [Fact]
    public async Task Announcement_is_empty_for_a_user_who_is_not_a_member()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.FifthExplorer, "explorer");
        var outing = OutingSeed.WalkersOutingInThreeDays;

        var scheduled = await client.GetFromJsonAsync<ScheduledOutingDto>($"/api/social/clubs/{outing.ClubId}/outings/scheduled", JsonOptions);

        scheduled!.Announcement.Should().BeNull();
    }

    [Fact]
    public async Task Owner_may_cancel_the_announced_outing()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var outing = OutingSeed.WalkersOutingInThreeDays;

        var scheduled = await client.GetFromJsonAsync<ScheduledOutingDto>($"/api/social/clubs/{outing.ClubId}/outings/scheduled", JsonOptions);

        scheduled!.Announcement!.CanCancel.Should().BeTrue();
    }

    [Fact]
    public async Task Regular_member_may_not_cancel_the_announced_outing()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");
        var outing = OutingSeed.WalkersOutingInThreeDays;

        var scheduled = await client.GetFromJsonAsync<ScheduledOutingDto>($"/api/social/clubs/{outing.ClubId}/outings/scheduled", JsonOptions);

        scheduled!.Announcement!.CanCancel.Should().BeFalse();
    }

    [Fact]
    public async Task Owner_may_wrap_up_the_outing_on_its_departure_day()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var outing = OutingSeed.CyclistsOutingDepartingToday;

        var scheduled = await client.GetFromJsonAsync<ScheduledOutingDto>($"/api/social/clubs/{outing.ClubId}/outings/scheduled", JsonOptions);

        scheduled!.Announcement!.CanWrapUp.Should().BeTrue();
    }

    [Fact]
    public async Task Regular_member_may_not_wrap_up_the_outing_on_its_departure_day()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.FourthExplorer, "explorer");
        var outing = OutingSeed.CyclistsOutingDepartingToday;

        var scheduled = await client.GetFromJsonAsync<ScheduledOutingDto>($"/api/social/clubs/{outing.ClubId}/outings/scheduled", JsonOptions);

        scheduled!.Announcement!.CanWrapUp.Should().BeFalse();
    }
}
