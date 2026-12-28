using FluentAssertions;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Social.Domain.Clubs;
using Social.Domain.Outings;
using Xunit;

namespace Social.Tests.Unit.Outings;

public class OutingSchedulingTests
{
    private static readonly DateOnly Today = new(2026, 12, 28);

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

    // An outing scheduled on the given day, departing the given number of days later, with one parcel per day.
    private static Outing ScheduleBy(Club club, Guid organizerId, DateOnly day, int daysAhead, List<Outing> upcomingOutings) =>
        OutingScheduling.Schedule(club, upcomingOutings, organizerId,
            new OutingDetails("Tajni izlazak", day.AddDays(daysAhead), "Kod Gradske kuće", new TimeOnly(9, 0), "Udobne cipele", "Vrdnička kula"),
            Enumerable.Range(0, daysAhead)
                .Select(offset => new OutingParcel(day.AddDays(offset), new Puzzle(PuzzleKind.Riddle, "Visoka sam, a nisam drvo.", ["kula"])))
                .ToList(),
            day);

    [Fact]
    public void Regular_member_cannot_schedule_an_outing()
    {
        var club = CreateClubWithAModeratorAndAMember();

        var scheduling = () => ScheduleBy(club, WellKnownUsers.ThirdExplorer, Today, 3, []);

        scheduling.Should().Throw<NotFoundException>();
    }

    [Fact]
    public void Regular_member_cannot_cancel_an_outing()
    {
        var club = CreateClubWithAModeratorAndAMember();
        var outing = ScheduleBy(club, WellKnownUsers.SecondExplorer, Today, 3, []);

        var cancellation = () => OutingScheduling.Cancel(club, outing, WellKnownUsers.ThirdExplorer, Today);

        cancellation.Should().Throw<NotFoundException>();
        outing.IsCancelled.Should().BeFalse();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public void Club_with_a_scheduled_outing_cannot_schedule_another_up_to_and_including_its_departure_day(int daysLater)
    {
        var club = CreateClubWithAModeratorAndAMember();
        var scheduledOuting = ScheduleBy(club, WellKnownUsers.SecondExplorer, Today, 3, []);

        var scheduling = () => ScheduleBy(club, WellKnownUsers.Explorer, Today.AddDays(daysLater), 3, [scheduledOuting]);

        scheduling.Should().Throw<DomainException>();
    }

    [Fact]
    public void Cancelled_outing_does_not_prevent_scheduling_a_new_one()
    {
        var club = CreateClubWithAModeratorAndAMember();
        var cancelledOuting = ScheduleBy(club, WellKnownUsers.SecondExplorer, Today, 3, []);
        cancelledOuting.Cancel(Today);

        var outing = ScheduleBy(club, WellKnownUsers.Explorer, Today, 5, [cancelledOuting]);

        outing.ClubId.Should().Be(club.Id);
    }

    [Fact]
    public void Cancelled_later_outing_and_scheduled_earlier_outing_prevent_scheduling_a_new_one()
    {
        var club = CreateClubWithAModeratorAndAMember();
        var earlierOuting = ScheduleBy(club, WellKnownUsers.Explorer, Today.AddDays(-2), 3, []);
        var cancelledLaterOuting = ScheduleBy(club, WellKnownUsers.SecondExplorer, Today.AddDays(-1), 7, []);
        cancelledLaterOuting.Cancel(Today);

        var scheduling = () => ScheduleBy(club, WellKnownUsers.Explorer, Today, 4, [cancelledLaterOuting, earlierOuting]);

        scheduling.Should().Throw<DomainException>();
    }
}
