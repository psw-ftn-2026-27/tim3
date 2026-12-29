using FluentAssertions;
using Shared.Tests;
using Social.Domain.Clubs;
using Social.Domain.OutingParticipations;
using Social.Domain.Outings;
using Xunit;

namespace Social.Tests.Unit.OutingParticipations;

public class OutingAnalysisTests
{
    private static readonly DateOnly DepartureDay = new(2025, 6, 15);
    private static readonly DateOnly FirstDay = DepartureDay.AddDays(-3);
    private static readonly DateOnly SecondDay = DepartureDay.AddDays(-2);
    private static readonly DateOnly ThirdDay = DepartureDay.AddDays(-1);

    // Explorer owns the club and organizes the outing; SecondExplorer to SixthExplorer are members.
    private static Club CreateClubWithFiveMembers()
    {
        var club = new Club(WellKnownUsers.Explorer, "Šetači", "Klub ljubitelja šetnji.", ["/api/media/images/setaci.jpg"]);
        Guid[] memberIds = [WellKnownUsers.SecondExplorer, WellKnownUsers.ThirdExplorer, WellKnownUsers.FourthExplorer,
            WellKnownUsers.FifthExplorer, WellKnownUsers.SixthExplorer];
        foreach (var memberId in memberIds)
        {
            club.Invite(WellKnownUsers.Explorer, memberId);
            club.AcceptInvitation(memberId);
        }
        return club;
    }

    // An outing the owner scheduled three days before the departure day, with a parcel on each of the three days.
    private static Outing CreateOuting(Club club) =>
        new(club.Id, WellKnownUsers.Explorer,
            new OutingDetails("Tajna šetnja", DepartureDay, "Kod Gradske kuće", new TimeOnly(9, 0), "Udobne cipele", "Vrdnička kula"),
            [
                new OutingParcel(FirstDay, new Puzzle(PuzzleKind.Question, "Koliko kapija ima tvrđava?", ["dvanaest"])),
                new OutingParcel(SecondDay, new Puzzle(PuzzleKind.ScrambledLetters, "AKLU", ["kula"])),
                new OutingParcel(ThirdDay, new Puzzle(PuzzleKind.Riddle, "Visoka sam, a nisam drvo.", ["kula"]))
            ],
            FirstDay);

    // A participation with the given answers, each a day and whether it was correct, in the order given.
    private static OutingParticipation Answered(Outing outing, Guid memberId, params (DateOnly Day, bool IsCorrect)[] answers)
    {
        var participation = new OutingParticipation(outing.Id, memberId);
        foreach (var (day, isCorrect) in answers)
        {
            participation.RecordAnswer(day, isCorrect);
        }
        return participation;
    }

    [Fact]
    public void Participant_is_a_current_member_who_attempted_and_not_one_who_only_opened_a_gift_a_former_member_or_the_organizer()
    {
        var club = CreateClubWithFiveMembers();
        var outing = CreateOuting(club);
        var openedOnly = new OutingParticipation(outing.Id, WellKnownUsers.ThirdExplorer);
        openedOnly.OpenParcel(FirstDay);
        List<OutingParticipation> participations =
        [
            Answered(outing, WellKnownUsers.SecondExplorer, (FirstDay, false)),
            openedOnly,
            Answered(outing, WellKnownUsers.FourthExplorer, (FirstDay, true)),
            Answered(outing, WellKnownUsers.Explorer, (FirstDay, true))
        ];
        club.RemoveMember(WellKnownUsers.Explorer, WellKnownUsers.FourthExplorer);

        var report = OutingAnalysis.Analyze(club, outing, participations);

        report.ParticipantIds.Should().Equal(WellKnownUsers.SecondExplorer);
        report.ParticipantCount.Should().Be(1);
        report.ParticipationShare.Should().Be(0.25);
    }

    [Fact]
    public void Share_of_participating_members_is_zero_when_the_organizer_is_the_only_member()
    {
        var club = new Club(WellKnownUsers.Explorer, "Šetači", "Klub ljubitelja šetnji.", ["/api/media/images/setaci.jpg"]);
        var outing = CreateOuting(club);

        var report = OutingAnalysis.Analyze(club, outing, []);

        report.ParticipationShare.Should().Be(0);
    }

    [Fact]
    public void Average_number_of_solved_puzzles_is_per_participant_and_members_who_solved_all_are_counted()
    {
        var club = CreateClubWithFiveMembers();
        var outing = CreateOuting(club);
        List<OutingParticipation> participations =
        [
            Answered(outing, WellKnownUsers.SecondExplorer, (FirstDay, true), (SecondDay, true), (ThirdDay, true)),
            Answered(outing, WellKnownUsers.ThirdExplorer, (FirstDay, false))
        ];

        var report = OutingAnalysis.Analyze(club, outing, participations);

        report.AverageSolved.Should().Be(1.5);
        report.SolvedAllCount.Should().Be(1);
    }

    [Fact]
    public void Average_number_of_solved_puzzles_is_zero_without_participants()
    {
        var club = CreateClubWithFiveMembers();
        var outing = CreateOuting(club);

        var report = OutingAnalysis.Analyze(club, outing, []);

        report.AverageSolved.Should().Be(0);
    }

    [Fact]
    public void Hardest_puzzle_has_the_smallest_share_of_solvers_among_those_who_attempted_it()
    {
        var club = CreateClubWithFiveMembers();
        var outing = CreateOuting(club);
        List<OutingParticipation> participations =
        [
            Answered(outing, WellKnownUsers.SecondExplorer, (FirstDay, true), (SecondDay, true)),
            Answered(outing, WellKnownUsers.ThirdExplorer, (FirstDay, true), (SecondDay, false))
        ];

        var report = OutingAnalysis.Analyze(club, outing, participations);

        report.HardestPuzzle!.Day.Should().Be(SecondDay);
        report.HardestPuzzle.SolvedShare.Should().Be(0.5);
    }

    [Fact]
    public void On_the_same_share_of_solvers_the_hardest_puzzle_has_more_wrong_attempts_per_member_who_attempted_it()
    {
        var club = CreateClubWithFiveMembers();
        var outing = CreateOuting(club);
        List<OutingParticipation> participations =
        [
            Answered(outing, WellKnownUsers.SecondExplorer, (FirstDay, false), (SecondDay, false), (SecondDay, false))
        ];

        var report = OutingAnalysis.Analyze(club, outing, participations);

        report.HardestPuzzle!.Day.Should().Be(SecondDay);
        report.HardestPuzzle.WrongAttemptsPerAttempter.Should().Be(2);
    }

    [Fact]
    public void On_the_same_share_and_wrong_attempts_the_hardest_puzzle_is_the_one_of_the_earlier_day()
    {
        var club = CreateClubWithFiveMembers();
        var outing = CreateOuting(club);
        List<OutingParticipation> participations =
        [
            Answered(outing, WellKnownUsers.SecondExplorer, (ThirdDay, false), (SecondDay, false))
        ];

        var report = OutingAnalysis.Analyze(club, outing, participations);

        report.HardestPuzzle!.Day.Should().Be(SecondDay);
    }

    [Fact]
    public void There_is_no_hardest_puzzle_when_nobody_attempted_one()
    {
        var club = CreateClubWithFiveMembers();
        var outing = CreateOuting(club);
        var openedOnly = new OutingParticipation(outing.Id, WellKnownUsers.SecondExplorer);
        openedOnly.OpenParcel(FirstDay);

        var report = OutingAnalysis.Analyze(club, outing, [openedOnly]);

        report.HardestPuzzle.Should().BeNull();
    }

    [Fact]
    public void At_most_three_top_solvers_are_shown_from_the_most_solved_puzzles_and_then_the_fewer_wrong_attempts()
    {
        var club = CreateClubWithFiveMembers();
        var outing = CreateOuting(club);
        List<OutingParticipation> participations =
        [
            Answered(outing, WellKnownUsers.SecondExplorer, (FirstDay, false), (FirstDay, true)),
            Answered(outing, WellKnownUsers.ThirdExplorer, (FirstDay, true), (SecondDay, true)),
            Answered(outing, WellKnownUsers.FourthExplorer, (FirstDay, true)),
            Answered(outing, WellKnownUsers.FifthExplorer, (FirstDay, false), (FirstDay, false), (FirstDay, true))
        ];

        var report = OutingAnalysis.Analyze(club, outing, participations);

        report.TopSolvers.Select(solver => solver.MemberId)
            .Should().Equal(WellKnownUsers.ThirdExplorer, WellKnownUsers.FourthExplorer, WellKnownUsers.SecondExplorer);
    }

    [Fact]
    public void Member_without_a_solved_puzzle_is_not_among_the_top_solvers()
    {
        var club = CreateClubWithFiveMembers();
        var outing = CreateOuting(club);
        List<OutingParticipation> participations =
        [
            Answered(outing, WellKnownUsers.SecondExplorer, (FirstDay, true)),
            Answered(outing, WellKnownUsers.ThirdExplorer, (FirstDay, false))
        ];

        var report = OutingAnalysis.Analyze(club, outing, participations);

        report.TopSolvers.Select(solver => solver.MemberId).Should().Equal(WellKnownUsers.SecondExplorer);
    }
}
