using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Shared.Tests;
using Social.Application.ClubActivity;
using Social.Tests.Integration.Seeds;
using Xunit;

namespace Social.Tests.Integration.ClubActivity;

public class ClubActivityQueryTests : BaseIntegrationTest
{
    public ClubActivityQueryTests(SocialApiFactory factory) : base(factory) { }

    [Fact]
    public async Task User_who_is_not_a_member_sees_the_activity_of_the_seeded_club_with_named_members_and_without_the_former_member()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.FourthExplorer, "explorer");
        var club = ClubSeed.WalkersWithAModeratorAMemberAndAFormerMember;
        var expectedTotal = ChronicleSeed.All.Count(entry => entry.ClubId == club.Id);

        var activity = await client.GetFromJsonAsync<ClubActivityDto>($"/api/social/clubs/{club.Id}/activity", JsonOptions);

        activity!.TotalOutings.Should().Be(expectedTotal);
        activity.MostActiveMembers.Should().NotContain(member => member.UserId == WellKnownUsers.FourthExplorer);
        activity.MostActiveMembers.Should().Contain(member => member.UserId == WellKnownUsers.SecondExplorer
            && member.DisplayName == "second.explorer");
    }

    [Fact]
    public async Task Activity_of_a_club_that_does_not_exist_is_not_found()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.FourthExplorer, "explorer");

        var response = await client.GetAsync($"/api/social/clubs/{Guid.NewGuid()}/activity");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Anonymous_user_cannot_see_the_activity_of_a_club()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync($"/api/social/clubs/{ClubSeed.WalkersWithAModeratorAMemberAndAFormerMember.Id}/activity");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
