using FluentAssertions;
using Identity.Core.Sessions;
using Xunit;

namespace Identity.Tests.Unit;

public sealed class SessionTests
{
    private const string FirstToken = "first";
    private const string SecondToken = "second";
    private const string ThirdToken = "third";

    private static readonly DateTime StartedAt = new(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime RefreshedAt = StartedAt.AddDays(7);

    [Fact]
    public void Refreshed_session_gets_a_new_token_valid_for_seven_days()
    {
        var session = StartedSession();

        var outcome = session.Refresh(FirstToken, SecondToken, RefreshedAt);

        outcome.Should().Be(RefreshOutcome.Renewed);
        session.Tokens.Should().ContainSingle(token => token.Hash == SecondToken)
            .Which.ExpiresAt.Should().Be(RefreshedAt.AddDays(7));
    }

    [Fact]
    public void Session_is_not_refreshed_after_seven_days_without_a_refresh()
    {
        var session = RefreshedSession();

        var outcome = session.Refresh(SecondToken, ThirdToken, RefreshedAt.AddDays(7).AddSeconds(1));

        outcome.Should().Be(RefreshOutcome.Expired);
        session.Tokens.Should().NotContain(token => token.Hash == ThirdToken);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10)]
    public void Used_token_that_arrives_within_ten_seconds_does_not_end_the_session(int secondsLater)
    {
        var session = RefreshedSession();

        var outcome = session.Refresh(FirstToken, ThirdToken, RefreshedAt.AddSeconds(secondsLater));

        outcome.Should().Be(RefreshOutcome.Renewed);
        session.EndReason.Should().BeNull();
        session.Tokens.Should().Contain(token => token.Hash == ThirdToken);
    }

    [Fact]
    public void Used_token_that_arrives_after_ten_seconds_ends_the_session()
    {
        var session = RefreshedSession();
        var arrivedAt = RefreshedAt.AddSeconds(11);

        var outcome = session.Refresh(FirstToken, ThirdToken, arrivedAt);

        outcome.Should().Be(RefreshOutcome.TokenReused);
        session.EndReason.Should().Be(SessionEndReason.TokenReused);
        session.EndedAt.Should().Be(arrivedAt);
    }

    [Theory]
    [InlineData(SessionEndReason.LoggedOut, RefreshOutcome.LoggedOut)]
    [InlineData(SessionEndReason.PasswordChanged, RefreshOutcome.PasswordChanged)]
    [InlineData(SessionEndReason.TokenReused, RefreshOutcome.TokenReused)]
    [InlineData(SessionEndReason.Banned, RefreshOutcome.Banned)]
    public void Ended_session_is_not_refreshed(SessionEndReason reason, RefreshOutcome expected)
    {
        var session = StartedSession();
        session.End(reason, StartedAt.AddHours(1));

        var outcome = session.Refresh(FirstToken, SecondToken, StartedAt.AddHours(2));

        outcome.Should().Be(expected);
        session.Tokens.Should().NotContain(token => token.Hash == SecondToken);
    }

    private static Session StartedSession()
    {
        return new Session(Guid.NewGuid(), FirstToken, StartedAt);
    }

    // Refreshed at the last moment at which the first token is still valid.
    private static Session RefreshedSession()
    {
        var session = StartedSession();
        session.Refresh(FirstToken, SecondToken, RefreshedAt);
        return session;
    }
}
