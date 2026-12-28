using FluentAssertions;
using Shared.Tests;
using Social.Domain.Profiles;
using Xunit;

namespace Social.Tests.Unit.Profiles;

public class ProfileEarnedVisibilityTests
{
    private static readonly Guid Owner = WellKnownUsers.Explorer;
    private static readonly Guid Viewer = WellKnownUsers.SecondExplorer;

    private static Profile ProfileWithEveryoneToursAndFollowersOnlyAchievements()
    {
        var profile = new Profile(Owner);
        profile.UpdateIdentity(
            "/avatar.jpg",
            new Bio("Planinar.", ProfileVisibility.Everyone),
            new ReadinessStatus("Spreman.", ProfileVisibility.Everyone),
            ProfileVisibility.Everyone,
            ProfileVisibility.FollowersOnly);
        return profile;
    }

    [Fact]
    public void Owner_sees_both_earned_segments_regardless_of_visibility()
    {
        var profile = ProfileWithEveryoneToursAndFollowersOnlyAchievements();

        var earned = profile.EarnedVisibleTo(Owner, false);

        earned.ShowCompletedTours.Should().BeTrue();
        earned.ShowAchievements.Should().BeTrue();
    }

    [Fact]
    public void Follower_also_sees_the_followers_only_earned_segment()
    {
        var profile = ProfileWithEveryoneToursAndFollowersOnlyAchievements();

        var earned = profile.EarnedVisibleTo(Viewer, true);

        earned.ShowCompletedTours.Should().BeTrue();
        earned.ShowAchievements.Should().BeTrue();
    }

    [Fact]
    public void Non_follower_sees_only_the_everyone_earned_segment()
    {
        var profile = ProfileWithEveryoneToursAndFollowersOnlyAchievements();

        var earned = profile.EarnedVisibleTo(Viewer, false);

        earned.ShowCompletedTours.Should().BeTrue();
        earned.ShowAchievements.Should().BeFalse();
    }
}
