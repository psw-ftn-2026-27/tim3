using FluentAssertions;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Social.Domain.Clubs;
using Social.Domain.OutingParticipations;
using Social.Domain.Outings;
using Xunit;

namespace Social.Tests.Unit.OutingParticipations;

public class ParcelSolvingTests
{
    private static readonly DateOnly Today = new(2026, 12, 28);

    // Explorer owns the club and organizes the outing; ThirdExplorer is a member; FifthExplorer is not.
    private static Club CreateClub()
    {
        var club = new Club(WellKnownUsers.Explorer, "Šetači", "Klub ljubitelja šetnji.", ["/api/media/images/setaci.jpg"]);
        club.Invite(WellKnownUsers.Explorer, WellKnownUsers.ThirdExplorer);
        club.AcceptInvitation(WellKnownUsers.ThirdExplorer);
        return club;
    }

    private static Outing CreateOuting(Club club) =>
        new(club.Id, WellKnownUsers.Explorer,
            new OutingDetails("Tajni izlazak", Today.AddDays(3), "Kod Gradske kuće", new TimeOnly(9, 0), "Udobne cipele", "Vrdnička kula"),
            Enumerable.Range(0, 3)
                .Select(offset => new OutingParcel(Today.AddDays(offset), new Puzzle(PuzzleKind.Riddle, "Visoka sam, a nisam drvo.", ["kula"])))
                .ToList(),
            Today);

    [Fact]
    public void Member_without_a_participation_is_invited()
    {
        var club = CreateClub();
        var outing = CreateOuting(club);

        var shouldInvite = ParcelSolving.ShouldInvite(new ParcelSolver(club, outing, null, WellKnownUsers.ThirdExplorer), Today);

        shouldInvite.Should().BeTrue();
    }

    [Fact]
    public void Organizer_is_not_invited()
    {
        var club = CreateClub();
        var outing = CreateOuting(club);

        var shouldInvite = ParcelSolving.ShouldInvite(new ParcelSolver(club, outing, null, WellKnownUsers.Explorer), Today);

        shouldInvite.Should().BeFalse();
    }

    [Fact]
    public void Organizer_cannot_answer()
    {
        var club = CreateClub();
        var outing = CreateOuting(club);

        var answering = () => ParcelSolving.SubmitAnswer(new ParcelSolver(club, outing, null, WellKnownUsers.Explorer), Today, "kula", Today);

        answering.Should().Throw<NotFoundException>();
    }

    [Fact]
    public void User_who_is_not_a_member_cannot_answer()
    {
        var club = CreateClub();
        var outing = CreateOuting(club);

        var answering = () => ParcelSolving.SubmitAnswer(new ParcelSolver(club, outing, null, WellKnownUsers.FifthExplorer), Today, "kula", Today);

        answering.Should().Throw<NotFoundException>();
    }

    [Fact]
    public void Answer_on_the_departure_day_is_rejected()
    {
        var club = CreateClub();
        var outing = CreateOuting(club);
        var departureDay = Today.AddDays(3);

        var answering = () => ParcelSolving.SubmitAnswer(new ParcelSolver(club, outing, null, WellKnownUsers.ThirdExplorer),
            Today.AddDays(2), "kula", departureDay);

        answering.Should().Throw<DomainException>();
    }

    [Fact]
    public void Answer_for_a_cancelled_outing_is_rejected()
    {
        var club = CreateClub();
        var outing = CreateOuting(club);
        outing.Cancel(Today);

        var answering = () => ParcelSolving.SubmitAnswer(new ParcelSolver(club, outing, null, WellKnownUsers.ThirdExplorer),
            Today, "kula", Today);

        answering.Should().Throw<DomainException>();
    }
}
