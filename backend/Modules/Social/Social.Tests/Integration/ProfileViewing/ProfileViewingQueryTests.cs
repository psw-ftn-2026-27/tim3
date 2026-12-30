using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Shared.Tests;
using Social.Application.Profiles;
using Social.Application.ProfileViewing;
using Social.Domain.Profiles;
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
    public async Task A_non_follower_sees_the_everyone_earned_segment_with_data_from_the_contracts_but_not_the_followers_only_one()
    {
        var viewed = ProfileSeed.FourthExplorerFollowingThirdExplorerAndAUserWhoDoesNotFollowBack;
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync($"/api/social/profiles/{viewed.UserId}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var profile = await response.Content.ReadFromJsonAsync<ViewedProfileDto>(JsonOptions);
        profile!.CompletedTours.Should().ContainSingle();
        profile.CompletedTours![0].Name.Should().Be("Fruška gora");
        profile.CompletedTours[0].Difficulty.Should().Be("Srednja");
        profile.Achievements.Should().BeNull();
    }

    [Fact]
    public async Task A_user_with_no_completed_tours_and_no_experience_has_empty_earned_segments()
    {
        var viewed = ProfileSeed.ThirdExplorerFollowingFourthExplorerAndAnotherUser;
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var response = await client.GetAsync($"/api/social/profiles/{viewed.UserId}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var profile = await response.Content.ReadFromJsonAsync<ViewedProfileDto>(JsonOptions);
        profile!.CompletedTours.Should().BeEmpty();
        profile.Achievements.Should().NotBeNull();
        profile.Achievements!.TotalExperience.Should().Be(0);
        profile.Achievements.EarnedTitles.Should().BeEmpty();
    }

    [Fact]
    public async Task A_viewed_profile_shows_the_user_follower_and_following_counts()
    {
        var viewed = ProfileSeed.ThirdExplorerFollowingFourthExplorerAndAnotherUser;
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync($"/api/social/profiles/{viewed.UserId}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var profile = await response.Content.ReadFromJsonAsync<ViewedProfileDto>(JsonOptions);
        profile!.FollowerCount.Should().Be(1);
        profile.FollowingCount.Should().Be(2);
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
    public async Task A_user_with_a_pending_request_from_the_viewer_is_shown_with_the_request_that_can_be_canceled()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var pendingRequestId = ProfileSeed.ExplorerPendingToSecondExplorer.SentRequests.Single().Id;

        var response = await client.GetAsync($"/api/social/profiles/{WellKnownUsers.SecondExplorer}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var profile = await response.Content.ReadFromJsonAsync<ViewedProfileDto>(JsonOptions);
        profile!.Relation.Should().Be(new RelationDto(RelationKind.Pending, pendingRequestId, null));
    }

    [Fact]
    public async Task A_user_followed_by_people_the_viewer_follows_is_shown_with_their_number()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SixthExplorer, "explorer");

        var response = await client.GetAsync($"/api/social/profiles/{WellKnownUsers.FourthExplorer}/connection");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var connection = await response.Content.ReadFromJsonAsync<ConnectionDto>(JsonOptions);
        connection.Should().Be(new ConnectionDto(ConnectionKind.SharedFollows, 3));
    }

    [Fact]
    public async Task A_user_connected_through_more_people_is_shown_as_distant_without_a_number()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SixthExplorer, "explorer");

        var response = await client.GetAsync($"/api/social/profiles/{WellKnownUsers.ThirdExplorer}/connection");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var connection = await response.Content.ReadFromJsonAsync<ConnectionDto>(JsonOptions);
        connection.Should().Be(new ConnectionDto(ConnectionKind.Distant, null));
    }

    [Fact]
    public async Task A_followed_user_has_no_connection_to_show_even_when_the_graph_offers_one()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

        var response = await client.GetAsync($"/api/social/profiles/{WellKnownUsers.FourthExplorer}/connection");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var connection = await response.Content.ReadFromJsonAsync<ConnectionDto>(JsonOptions);
        connection.Should().Be(new ConnectionDto(ConnectionKind.None, null));
    }

    [Fact]
    public async Task An_unavailable_graph_means_no_connection_to_show_and_not_an_error()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync($"/api/social/profiles/{WellKnownUsers.ThirdExplorer}/connection");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var connection = await response.Content.ReadFromJsonAsync<ConnectionDto>(JsonOptions);
        connection.Should().Be(new ConnectionDto(ConnectionKind.None, null));
    }

    [Fact]
    public async Task An_anonymous_user_cannot_see_a_connection()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync($"/api/social/profiles/{WellKnownUsers.FourthExplorer}/connection");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task An_administrator_cannot_see_a_connection()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync($"/api/social/profiles/{WellKnownUsers.FourthExplorer}/connection");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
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
