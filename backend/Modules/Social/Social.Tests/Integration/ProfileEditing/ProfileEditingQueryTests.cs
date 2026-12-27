using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Shared.Tests;
using Social.Application.ProfileEditing;
using Social.Domain.Profiles;
using Social.Tests.Integration.Seeds;
using Xunit;

namespace Social.Tests.Integration.ProfileEditing;

public class ProfileEditingQueryTests : BaseIntegrationTest
{
    public ProfileEditingQueryTests(SocialApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Reading_the_owner_identity_returns_the_stored_values_with_each_segment_visibility()
    {
        var profile = ProfileSeed.SixthExplorerWithAFilledIdentity;
        var client = Factory.CreateClientFor(profile.UserId, "explorer");

        var response = await client.GetAsync("/api/social/profile/identity");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var identity = await response.Content.ReadFromJsonAsync<MyIdentityDto>(JsonOptions);
        identity!.AvatarUrl.Should().Be(profile.AvatarUrl);
        identity.Bio.Should().Be(profile.Bio.Text);
        identity.BioVisibility.Should().Be(ProfileVisibility.Everyone);
        identity.ReadinessStatus.Should().Be(profile.ReadinessStatus.Text);
        identity.ReadinessStatusVisibility.Should().Be(ProfileVisibility.FollowersOnly);
        identity.CompletedToursVisibility.Should().Be(ProfileVisibility.Everyone);
        identity.AchievementsVisibility.Should().Be(ProfileVisibility.FollowersOnly);
    }
}
