using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Shared.Tests;
using Social.Application.ProfileEditing;
using Social.Domain.Profiles;
using Social.Infrastructure.Persistence;
using Xunit;

namespace Social.Tests.Integration.ProfileEditing;

public class ProfileEditingCommandTests : BaseIntegrationTest
{
    public ProfileEditingCommandTests(SocialApiFactory factory) : base(factory) { }

    [Fact]
    public async Task User_updates_their_identity_and_each_segment_is_stored_with_its_visibility()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.NinthExplorer, "explorer");
        var request = new UpdateIdentityDto(
            "/api/media/images/avatar.jpg",
            "Ljubitelj dugih šetnji.",
            ProfileVisibility.Everyone,
            "Tražim društvo za planinu.",
            ProfileVisibility.FollowersOnly,
            ProfileVisibility.Everyone,
            ProfileVisibility.Everyone);

        var response = await client.PutAsJsonAsync("/api/social/profile/identity", request);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        var stored = assertContext.Profiles.Single(profile => profile.UserId == WellKnownUsers.NinthExplorer);
        stored.AvatarUrl.Should().Be("/api/media/images/avatar.jpg");
        stored.Bio.Text.Should().Be("Ljubitelj dugih šetnji.");
        stored.Bio.Visibility.Should().Be(ProfileVisibility.Everyone);
        stored.ReadinessStatus.Text.Should().Be("Tražim društvo za planinu.");
        stored.ReadinessStatus.Visibility.Should().Be(ProfileVisibility.FollowersOnly);
    }

    [Fact]
    public async Task User_sets_the_earned_segment_visibilities_and_both_are_stored_on_the_profile()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.NinthExplorer, "explorer");
        var request = new UpdateIdentityDto(
            null,
            "",
            ProfileVisibility.Everyone,
            "",
            ProfileVisibility.Everyone,
            ProfileVisibility.FollowersOnly,
            ProfileVisibility.FollowersOnly);

        var response = await client.PutAsJsonAsync("/api/social/profile/identity", request);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        var stored = assertContext.Profiles.Single(profile => profile.UserId == WellKnownUsers.NinthExplorer);
        stored.CompletedToursVisibility.Should().Be(ProfileVisibility.FollowersOnly);
        stored.AchievementsVisibility.Should().Be(ProfileVisibility.FollowersOnly);
    }

    [Fact]
    public async Task Anonymous_user_cannot_update_an_identity()
    {
        var client = Factory.CreateClient();
        var request = new UpdateIdentityDto(null, "", ProfileVisibility.Everyone, "", ProfileVisibility.Everyone, ProfileVisibility.Everyone, ProfileVisibility.Everyone);

        var response = await client.PutAsJsonAsync("/api/social/profile/identity", request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_update_an_identity()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var request = new UpdateIdentityDto(null, "", ProfileVisibility.Everyone, "", ProfileVisibility.Everyone, ProfileVisibility.Everyone, ProfileVisibility.Everyone);

        var response = await client.PutAsJsonAsync("/api/social/profile/identity", request);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
