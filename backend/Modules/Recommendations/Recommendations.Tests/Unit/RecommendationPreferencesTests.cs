using FluentAssertions;
using Recommendations.Core.Preferences;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Recommendations.Tests.Unit;

public class RecommendationPreferencesTests
{
    [Fact]
    public void User_cannot_dismiss_themselves()
    {
        var preferences = new RecommendationPreferences(WellKnownUsers.Explorer);

        var dismissing = () => preferences.DismissUser(WellKnownUsers.Explorer);

        dismissing.Should().Throw<DomainException>();
        preferences.DismissedUserIds.Should().BeEmpty();
    }
}
