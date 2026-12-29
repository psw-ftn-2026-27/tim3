using FluentAssertions;
using Identity.Core.BanHistories;
using Shared.Domain.Exceptions;
using Xunit;

namespace Identity.Tests.Unit;

public sealed class BanHistoryTests
{
    private static readonly Guid AdministratorId = Guid.NewGuid();
    private static readonly DateTime BannedAt = new(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(BanDuration.SevenDays, 7)]
    [InlineData(BanDuration.ThirtyDays, 30)]
    public void Temporary_ban_ends_by_itself_when_its_time_passes(BanDuration duration, int days)
    {
        var end = BannedAt.AddDays(days);

        var history = BannedHistory(duration);

        history.ActiveBanAt(end.AddSeconds(-1)).Should().NotBeNull();
        history.ActiveBanAt(end).Should().BeNull();
    }

    [Fact]
    public void Permanent_ban_does_not_end_by_itself()
    {
        var history = BannedHistory(BanDuration.Permanent);

        var ban = history.ActiveBanAt(BannedAt.AddYears(100));

        ban.Should().NotBeNull();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Ban_without_a_reason_is_rejected(string reason)
    {
        var history = new BanHistory(Guid.NewGuid());

        var ban = () => history.Ban(new BanDecision(BanDuration.SevenDays, reason, AdministratorId, BannedAt), false);

        ban.Should().Throw<DomainException>();
        history.Bans.Should().BeEmpty();
    }

    [Fact]
    public void Administrator_cannot_be_banned()
    {
        var history = new BanHistory(Guid.NewGuid());

        var ban = () => history.Ban(new BanDecision(BanDuration.SevenDays, "Spam", AdministratorId, BannedAt), true);

        ban.Should().Throw<DomainException>();
        history.Bans.Should().BeEmpty();
    }

    [Fact]
    public void Banned_account_cannot_be_banned_again()
    {
        var history = BannedHistory(BanDuration.SevenDays);

        var ban = () => history.Ban(new BanDecision(BanDuration.Permanent, "Insults", AdministratorId, BannedAt.AddDays(1)), false);

        ban.Should().Throw<DomainException>();
        history.Bans.Should().ContainSingle().Which.Duration.Should().Be(BanDuration.SevenDays);
    }

    [Fact]
    public void Lifted_ban_is_no_longer_active_but_stays_recorded()
    {
        var history = BannedHistory(BanDuration.Permanent);
        var liftedAt = BannedAt.AddDays(1);

        history.Lift(AdministratorId, liftedAt);

        history.ActiveBanAt(liftedAt).Should().BeNull();
        var ban = history.Bans.Should().ContainSingle().Subject;
        ban.Reason.Should().Be("Spam");
        ban.LiftedBy.Should().Be(AdministratorId);
        ban.LiftedAt.Should().Be(liftedAt);
    }

    private static BanHistory BannedHistory(BanDuration duration)
    {
        var history = new BanHistory(Guid.NewGuid());
        history.Ban(new BanDecision(duration, "Spam", AdministratorId, BannedAt), false);
        return history;
    }
}
