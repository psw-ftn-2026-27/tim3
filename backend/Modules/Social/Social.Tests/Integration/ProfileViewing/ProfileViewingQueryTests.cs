using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Shared.Tests;
using Social.Application.ProfileViewing;
using Social.Tests.Integration.Seeds;
using Xunit;

namespace Social.Tests.Integration.ProfileViewing;

public class ProfileViewingQueryTests : BaseIntegrationTest
{
    public ProfileViewingQueryTests(SocialApiFactory factory) : base(factory) { }

    [Fact]
    public async Task A_non_follower_sees_the_basic_identity_and_the_everyone_segments_but_not_the_followers_only_ones()
    {
        var viewed = ProfileSeed.FourthExplorerFollowingThirdExplorerAndAUserWhoDoesNotFollowBack;
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync($"/api/social/profiles/{viewed.UserId}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var profile = await response.Content.ReadFromJsonAsync<ViewedProfileDto>(JsonOptions);
        profile!.UserId.Should().Be(viewed.UserId);
        profile.DisplayName.Should().Be("fourth.explorer");
        profile.AvatarUrl.Should().Be(viewed.AvatarUrl);
        profile.Bio.Should().Be(viewed.Bio.Text);
        profile.ReadinessStatus.Should().BeNull();
    }

    [Fact]
    public async Task An_existing_user_without_a_profile_shows_the_basic_identity_without_an_error()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync($"/api/social/profiles/{WellKnownUsers.SecondExplorer}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var profile = await response.Content.ReadFromJsonAsync<ViewedProfileDto>(JsonOptions);
        profile!.UserId.Should().Be(WellKnownUsers.SecondExplorer);
        profile.DisplayName.Should().Be("second.explorer");
        profile.AvatarUrl.Should().BeNull();
        profile.Bio.Should().BeNull();
        profile.ReadinessStatus.Should().BeNull();
    }

    [Fact]
    public async Task A_request_for_a_user_that_does_not_exist_is_not_found()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync($"/api/social/profiles/{WellKnownUsers.NinthExplorer}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task An_anonymous_user_cannot_view_a_profile()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync($"/api/social/profiles/{WellKnownUsers.FourthExplorer}");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task An_administrator_cannot_view_a_profile()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync($"/api/social/profiles/{WellKnownUsers.FourthExplorer}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
