using FluentAssertions;
using Shared.Tests;
using Social.Domain.Profiles;
using Xunit;

namespace Social.Tests.Unit.Profiles;

public class FollowSuggestionRuleTests
{
    private static readonly DateTime Now = new(2026, 11, 1, 12, 0, 0, DateTimeKind.Utc);

    private readonly Profile _user = new(WellKnownUsers.Explorer);
    private readonly Profile _candidate = new(WellKnownUsers.SecondExplorer);

    [Fact]
    public void Person_the_user_has_no_relation_with_can_be_suggested()
    {
        var canSuggest = FollowSuggestionRule.CanSuggest(_user, _candidate, Now);

        canSuggest.Should().BeTrue();
    }

    [Fact]
    public void Person_the_user_already_follows_is_not_suggested()
    {
        _user.SendFollowRequest(_candidate.UserId, true, Now.AddDays(-1));

        var canSuggest = FollowSuggestionRule.CanSuggest(_user, _candidate, Now);

        canSuggest.Should().BeFalse();
    }

    [Fact]
    public void Person_with_a_pending_request_from_the_user_is_not_suggested()
    {
        _user.SendFollowRequest(_candidate.UserId, false, Now.AddDays(-1));

        var canSuggest = FollowSuggestionRule.CanSuggest(_user, _candidate, Now);

        canSuggest.Should().BeFalse();
    }

    [Theory]
    [InlineData(6, false)]
    [InlineData(8, true)]
    public void Person_who_rejected_the_user_is_suggested_again_only_after_seven_days(int daysSinceRejection, bool expected)
    {
        _user.SendFollowRequest(_candidate.UserId, false, Now.AddDays(-daysSinceRejection));
        _user.RejectFollowRequest(_user.SentRequests[0].Id, _candidate.UserId, Now.AddDays(-daysSinceRejection));

        var canSuggest = FollowSuggestionRule.CanSuggest(_user, _candidate, Now);

        canSuggest.Should().Be(expected);
    }

    [Fact]
    public void Person_who_removed_the_user_from_their_followers_is_not_suggested()
    {
        _user.SendFollowRequest(_candidate.UserId, true, Now.AddDays(-1));
        FollowerRemoval.Remove(_candidate, _user);

        var canSuggest = FollowSuggestionRule.CanSuggest(_user, _candidate, Now);

        canSuggest.Should().BeFalse();
    }
}
