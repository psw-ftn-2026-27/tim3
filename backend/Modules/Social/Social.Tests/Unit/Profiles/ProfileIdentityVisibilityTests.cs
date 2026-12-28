using FluentAssertions;
using Shared.Tests;
using Social.Domain.Profiles;
using Xunit;

namespace Social.Tests.Unit.Profiles;

public class ProfileIdentityVisibilityTests
{
    private static readonly Guid Owner = WellKnownUsers.Explorer;
    private static readonly Guid Viewer = WellKnownUsers.SecondExplorer;

    private static Profile ProfileWithEveryoneBioAndFollowersOnlyStatus()
    {
        var profile = new Profile(Owner);
        profile.UpdateIdentity(
            "/avatar.jpg",
            new Bio("Planinar.", ProfileVisibility.Everyone),
            new ReadinessStatus("Spreman.", ProfileVisibility.FollowersOnly),
            ProfileVisibility.Everyone,
            ProfileVisibility.Everyone);
        return profile;
    }

    [Fact]
    public void Owner_sees_every_segment_regardless_of_visibility()
    {
        var profile = new Profile(Owner);
        profile.UpdateIdentity(
            "/avatar.jpg",
            new Bio("Planinar.", ProfileVisibility.FollowersOnly),
            new ReadinessStatus("Spreman.", ProfileVisibility.FollowersOnly),
            ProfileVisibility.Everyone,
            ProfileVisibility.Everyone);

        var visible = profile.IdentityVisibleTo(Owner, false);

        visible.Bio.Should().NotBeNull();
        visible.ReadinessStatus.Should().NotBeNull();
    }

    [Fact]
    public void Follower_also_sees_the_followers_only_segments()
    {
        var profile = ProfileWithEveryoneBioAndFollowersOnlyStatus();

        var visible = profile.IdentityVisibleTo(Viewer, true);

        visible.Bio.Should().NotBeNull();
        visible.ReadinessStatus.Should().NotBeNull();
    }

    [Fact]
    public void Non_follower_sees_only_the_everyone_segments()
    {
        var profile = ProfileWithEveryoneBioAndFollowersOnlyStatus();

        var visible = profile.IdentityVisibleTo(Viewer, false);

        visible.Bio.Should().NotBeNull();
        visible.ReadinessStatus.Should().BeNull();
    }
}
