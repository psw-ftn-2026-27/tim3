using FluentAssertions;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Social.Domain.ChronicleEntries;
using Social.Domain.Clubs;
using Social.Domain.Outings;
using Xunit;

namespace Social.Tests.Unit.ChronicleEntries;

public class OutingWrapUpTests
{
    // A fixed date in the past, so the entry's date is never in the future and the tests do not depend on the clock.
    private static readonly DateOnly DepartureDay = new(2025, 6, 15);

    // Explorer owns the club, SecondExplorer is a moderator, ThirdExplorer is a regular member.
    private static Club CreateClubWithAModeratorAndAMember()
    {
        var club = new Club(WellKnownUsers.Explorer, "Šetači", "Klub ljubitelja šetnji.", ["/api/media/images/setaci.jpg"]);
        club.Invite(WellKnownUsers.Explorer, WellKnownUsers.SecondExplorer);
        club.AcceptInvitation(WellKnownUsers.SecondExplorer);
        club.PromoteToModerator(WellKnownUsers.Explorer, WellKnownUsers.SecondExplorer);
        club.Invite(WellKnownUsers.Explorer, WellKnownUsers.ThirdExplorer);
        club.AcceptInvitation(WellKnownUsers.ThirdExplorer);
        return club;
    }

    // An outing the moderator scheduled three days before the departure day, with one parcel per day.
    private static Outing CreateOuting(Club club) =>
        new(club.Id, WellKnownUsers.SecondExplorer,
            new OutingDetails("Tajna šetnja", DepartureDay, "Kod Gradske kuće", new TimeOnly(9, 0), "Udobne cipele", "Vrdnička kula"),
            Enumerable.Range(-3, 3)
                .Select(offset => new OutingParcel(DepartureDay.AddDays(offset), new Puzzle(PuzzleKind.Riddle, "Visoka sam, a nisam drvo.", ["kula"])))
                .ToList(),
            DepartureDay.AddDays(-3));

    private static ChronicleEntry RecordBy(Club club, Outing outing, ChronicleEntry? existingEntry, Guid userId, DateOnly today) =>
        OutingWrapUp.Record(new AttendanceRecorder(club, outing, existingEntry, userId), [WellKnownUsers.ThirdExplorer],
            "Popeli smo se na kulu.", today);

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Attendance_is_recorded_on_the_departure_day_and_later(int daysAfterDeparture)
    {
        var club = CreateClubWithAModeratorAndAMember();
        var outing = CreateOuting(club);

        var entry = RecordBy(club, outing, null, WellKnownUsers.Explorer, DepartureDay.AddDays(daysAfterDeparture));

        entry.OutingId.Should().Be(outing.Id);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Statistics_can_be_seen_on_the_departure_day_and_later(int daysAfterDeparture)
    {
        var club = CreateClubWithAModeratorAndAMember();
        var outing = CreateOuting(club);

        var seeing = () => OutingWrapUp.EnsureCanBeSeenBy(club, outing, WellKnownUsers.Explorer, DepartureDay.AddDays(daysAfterDeparture));

        seeing.Should().NotThrow();
    }

    [Fact]
    public void Attendance_is_not_recorded_the_day_before_departure()
    {
        var club = CreateClubWithAModeratorAndAMember();
        var outing = CreateOuting(club);

        var recording = () => RecordBy(club, outing, null, WellKnownUsers.Explorer, DepartureDay.AddDays(-1));

        recording.Should().Throw<DomainException>();
    }

    [Fact]
    public void Statistics_cannot_be_seen_the_day_before_departure()
    {
        var club = CreateClubWithAModeratorAndAMember();
        var outing = CreateOuting(club);

        var seeing = () => OutingWrapUp.EnsureCanBeSeenBy(club, outing, WellKnownUsers.Explorer, DepartureDay.AddDays(-1));

        seeing.Should().Throw<DomainException>();
    }

    [Fact]
    public void Attendance_of_a_cancelled_outing_is_not_recorded()
    {
        var club = CreateClubWithAModeratorAndAMember();
        var outing = CreateOuting(club);
        outing.Cancel(DepartureDay.AddDays(-2));

        var recording = () => RecordBy(club, outing, null, WellKnownUsers.Explorer, DepartureDay);

        recording.Should().Throw<DomainException>();
    }

    [Fact]
    public void Statistics_of_a_cancelled_outing_cannot_be_seen()
    {
        var club = CreateClubWithAModeratorAndAMember();
        var outing = CreateOuting(club);
        outing.Cancel(DepartureDay.AddDays(-2));

        var seeing = () => OutingWrapUp.EnsureCanBeSeenBy(club, outing, WellKnownUsers.Explorer, DepartureDay);

        seeing.Should().Throw<DomainException>();
    }

    [Fact]
    public void Regular_member_cannot_record_the_attendance()
    {
        var club = CreateClubWithAModeratorAndAMember();
        var outing = CreateOuting(club);

        var recording = () => RecordBy(club, outing, null, WellKnownUsers.ThirdExplorer, DepartureDay);

        recording.Should().Throw<NotFoundException>();
    }

    [Fact]
    public void Regular_member_cannot_see_the_statistics()
    {
        var club = CreateClubWithAModeratorAndAMember();
        var outing = CreateOuting(club);

        var seeing = () => OutingWrapUp.EnsureCanBeSeenBy(club, outing, WellKnownUsers.ThirdExplorer, DepartureDay);

        seeing.Should().Throw<NotFoundException>();
    }

    [Fact]
    public void Outing_with_an_entry_no_longer_awaits_its_wrap_up()
    {
        var club = CreateClubWithAModeratorAndAMember();
        var outing = CreateOuting(club);
        var entry = RecordBy(club, outing, null, WellKnownUsers.Explorer, DepartureDay);

        var awaits = OutingWrapUp.AwaitsWrapUp(outing, entry, DepartureDay.AddDays(1));

        awaits.Should().BeFalse();
    }

    [Fact]
    public void Second_entry_for_the_same_outing_is_not_recorded()
    {
        var club = CreateClubWithAModeratorAndAMember();
        var outing = CreateOuting(club);
        var entry = RecordBy(club, outing, null, WellKnownUsers.Explorer, DepartureDay);

        var recording = () => RecordBy(club, outing, entry, WellKnownUsers.SecondExplorer, DepartureDay.AddDays(1));

        recording.Should().Throw<DomainException>();
    }

    [Fact]
    public void Entry_carries_the_outing_title_departure_day_destination_as_place_description_marked_members_and_outing()
    {
        var club = CreateClubWithAModeratorAndAMember();
        var outing = CreateOuting(club);

        var entry = OutingWrapUp.Record(new AttendanceRecorder(club, outing, null, WellKnownUsers.Explorer),
            [WellKnownUsers.SecondExplorer, WellKnownUsers.ThirdExplorer], "Popeli smo se na kulu.", DepartureDay);

        entry.ClubId.Should().Be(club.Id);
        entry.AuthorId.Should().Be(WellKnownUsers.Explorer);
        entry.OutingId.Should().Be(outing.Id);
        entry.Details.Title.Should().Be("Tajna šetnja");
        entry.Details.OutingDate.Should().Be(DepartureDay);
        entry.Details.Place.Should().Be("Vrdnička kula");
        entry.Details.Description.Should().Be("Popeli smo se na kulu.");
        entry.Details.Images.Should().BeEmpty();
        entry.Details.ParticipantIds.Should().BeEquivalentTo([WellKnownUsers.SecondExplorer, WellKnownUsers.ThirdExplorer]);
        entry.Details.KindAndPlacement.Kind.Should().Be(EntryKind.Outing);
    }
}
