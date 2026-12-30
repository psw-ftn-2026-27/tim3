using FluentAssertions;
using Games.Domain.ExplorerClubSelections;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Unit.ExplorerClubSelections;

public class ExplorerClubSelectionTests
{
    private static readonly DateTime SelectedAt = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime LockEnd = new(2026, 12, 31, 10, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Hikers = Guid.NewGuid();
    private static readonly Guid Cyclists = Guid.NewGuid();
    private static readonly Guid Rowers = Guid.NewGuid();

    private static ExplorerClubSelection SelectHikers() =>
        new(WellKnownUsers.Explorer, Hikers, [Hikers, Cyclists], SelectedAt);

    [Fact]
    public void Explorer_cannot_first_select_a_club_they_are_not_a_member_of()
    {
        var selecting = () => new ExplorerClubSelection(WellKnownUsers.Explorer, Rowers, [Hikers, Cyclists], SelectedAt);

        selecting.Should().Throw<DomainException>();
    }

    [Fact]
    public void Explorer_cannot_change_to_a_club_they_are_not_a_member_of()
    {
        var selection = SelectHikers();

        var changing = () => selection.ChangeClub(Rowers, [Hikers, Cyclists], LockEnd);

        changing.Should().Throw<DomainException>();
        selection.ClubId.Should().Be(Hikers);
    }

    [Fact]
    public void Explorer_cannot_change_the_club_before_30_days_pass()
    {
        var selection = SelectHikers();

        var changing = () => selection.ChangeClub(Cyclists, [Hikers, Cyclists], LockEnd.AddSeconds(-1));

        changing.Should().Throw<DomainException>();
        selection.ClubId.Should().Be(Hikers);
    }

    [Fact]
    public void Explorer_can_select_another_club_after_30_days_and_it_is_locked_again()
    {
        var selection = SelectHikers();

        selection.ChangeClub(Cyclists, [Hikers, Cyclists], LockEnd);

        selection.ClubId.Should().Be(Cyclists);
        selection.LockedUntil.Should().Be(LockEnd.AddDays(30));
    }

    [Fact]
    public void Explorer_who_left_the_selected_club_can_select_another_at_once()
    {
        var selection = SelectHikers();

        selection.ChangeClub(Cyclists, [Cyclists], SelectedAt.AddDays(1));

        selection.ClubId.Should().Be(Cyclists);
    }

    [Fact]
    public void Explorer_cannot_select_the_same_club_again()
    {
        var selection = SelectHikers();

        var changing = () => selection.ChangeClub(Hikers, [Hikers, Cyclists], LockEnd);

        changing.Should().Throw<DomainException>();
        selection.SelectedAt.Should().Be(SelectedAt);
    }
}
