using FluentAssertions;
using Shared.Tests;
using Social.Domain.ChronicleEntries;
using Social.Domain.Clubs;
using Xunit;

namespace Social.Tests.Unit.ChronicleEntries;

public class ClubActivityAnalysisTests
{
    // A fixed date in the past, so the outings below are never in the future and the tests do not depend on the clock.
    private static readonly DateOnly Today = new(2025, 6, 15);

    // Explorer owns the club; SecondExplorer, ThirdExplorer and FourthExplorer are members.
    private static Club CreateClubWithThreeMembers()
    {
        var club = new Club(WellKnownUsers.Explorer, "Šetači", "Klub ljubitelja šetnji.", ["/api/media/images/setaci.jpg"]);
        club.Invite(WellKnownUsers.Explorer, WellKnownUsers.SecondExplorer);
        club.AcceptInvitation(WellKnownUsers.SecondExplorer);
        club.Invite(WellKnownUsers.Explorer, WellKnownUsers.ThirdExplorer);
        club.AcceptInvitation(WellKnownUsers.ThirdExplorer);
        club.Invite(WellKnownUsers.Explorer, WellKnownUsers.FourthExplorer);
        club.AcceptInvitation(WellKnownUsers.FourthExplorer);
        return club;
    }

    private static ChronicleEntry EntryOn(Club club, DateOnly outingDate, List<Guid> participantIds) =>
        new(club.Id, club.OwnerId, null,
            new ChronicleEntryDetails("Šetnja", outingDate, "Stražilovo", "Šetnja do Stražilova.", [], participantIds, new EntryKindAndPlacement(EntryKind.Outing, null)));

    [Fact]
    public void Club_without_entries_has_only_zeros_and_no_busiest_month()
    {
        var club = CreateClubWithThreeMembers();

        var report = ClubActivityAnalysis.Analyze(club, [], Today);

        report.TotalOutings.Should().Be(0);
        report.OutingsInLastThreeMonths.Should().Be(0);
        report.AverageParticipants.Should().Be(0);
        report.BusiestMonth.Should().BeNull();
    }

    [Fact]
    public void Outing_exactly_three_months_ago_counts_as_recent_and_one_a_day_earlier_does_not()
    {
        var club = CreateClubWithThreeMembers();
        var threeMonthsAgo = Today.AddMonths(-3);
        List<ChronicleEntry> entries =
        [
            EntryOn(club, threeMonthsAgo, [WellKnownUsers.Explorer]),
            EntryOn(club, threeMonthsAgo.AddDays(-1), [WellKnownUsers.Explorer])
        ];

        var report = ClubActivityAnalysis.Analyze(club, entries, Today);

        report.OutingsInLastThreeMonths.Should().Be(1);
    }

    [Fact]
    public void Average_number_of_participants_counts_former_members()
    {
        var club = CreateClubWithThreeMembers();
        List<ChronicleEntry> entries =
        [
            EntryOn(club, Today, [WellKnownUsers.Explorer, WellKnownUsers.FourthExplorer]),
            EntryOn(club, Today, [WellKnownUsers.Explorer])
        ];
        club.RemoveMember(WellKnownUsers.Explorer, WellKnownUsers.FourthExplorer);

        var report = ClubActivityAnalysis.Analyze(club, entries, Today);

        report.AverageParticipants.Should().Be(1.5);
    }

    [Fact]
    public void Former_member_with_the_most_participations_is_not_ranked_and_at_most_three_members_are_shown()
    {
        var club = CreateClubWithThreeMembers();
        club.Invite(WellKnownUsers.Explorer, WellKnownUsers.FifthExplorer);
        club.AcceptInvitation(WellKnownUsers.FifthExplorer);
        List<ChronicleEntry> entries =
        [
            EntryOn(club, Today, [WellKnownUsers.FifthExplorer, WellKnownUsers.Explorer, WellKnownUsers.SecondExplorer, WellKnownUsers.ThirdExplorer]),
            EntryOn(club, Today, [WellKnownUsers.FifthExplorer, WellKnownUsers.Explorer, WellKnownUsers.SecondExplorer, WellKnownUsers.FourthExplorer]),
            EntryOn(club, Today, [WellKnownUsers.FifthExplorer, WellKnownUsers.Explorer])
        ];
        club.RemoveMember(WellKnownUsers.Explorer, WellKnownUsers.FifthExplorer);

        var report = ClubActivityAnalysis.Analyze(club, entries, Today);

        report.MostActiveMembers.Should().HaveCount(3);
        report.MostActiveMembers.Should().NotContain(member => member.UserId == WellKnownUsers.FifthExplorer);
        report.MostActiveMembers.Should().ContainEquivalentOf(new ActiveMember(WellKnownUsers.Explorer, 3));
        report.MostActiveMembers.Should().ContainEquivalentOf(new ActiveMember(WellKnownUsers.SecondExplorer, 2));
    }

    [Fact]
    public void Only_the_members_who_took_part_are_shown_when_fewer_than_three_did()
    {
        var club = CreateClubWithThreeMembers();
        List<ChronicleEntry> entries =
        [
            EntryOn(club, Today, [WellKnownUsers.Explorer, WellKnownUsers.SecondExplorer]),
            EntryOn(club, Today, [WellKnownUsers.Explorer])
        ];

        var report = ClubActivityAnalysis.Analyze(club, entries, Today);

        report.MostActiveMembers.Should().BeEquivalentTo(
            [new ActiveMember(WellKnownUsers.Explorer, 2), new ActiveMember(WellKnownUsers.SecondExplorer, 1)]);
    }

    [Fact]
    public void Of_two_months_with_the_same_number_of_outings_the_newer_one_is_the_busiest()
    {
        var club = CreateClubWithThreeMembers();
        List<ChronicleEntry> entries =
        [
            EntryOn(club, new DateOnly(2025, 3, 10), [WellKnownUsers.Explorer]),
            EntryOn(club, new DateOnly(2025, 3, 20), [WellKnownUsers.Explorer]),
            EntryOn(club, new DateOnly(2025, 4, 10), [WellKnownUsers.Explorer]),
            EntryOn(club, new DateOnly(2025, 5, 2), [WellKnownUsers.Explorer]),
            EntryOn(club, new DateOnly(2025, 5, 28), [WellKnownUsers.Explorer])
        ];

        var report = ClubActivityAnalysis.Analyze(club, entries, Today);

        report.BusiestMonth.Should().Be(new DateOnly(2025, 5, 1));
    }

    [Fact]
    public void Share_counts_only_current_members_in_recent_outings_so_an_older_outing_does_not_raise_it()
    {
        var club = CreateClubWithThreeMembers();
        club.Invite(WellKnownUsers.Explorer, WellKnownUsers.FifthExplorer);
        club.AcceptInvitation(WellKnownUsers.FifthExplorer);
        List<ChronicleEntry> entries =
        [
            EntryOn(club, Today, [WellKnownUsers.Explorer, WellKnownUsers.FifthExplorer]),
            EntryOn(club, Today.AddMonths(-4), [WellKnownUsers.SecondExplorer, WellKnownUsers.ThirdExplorer])
        ];
        club.RemoveMember(WellKnownUsers.Explorer, WellKnownUsers.FifthExplorer);

        var report = ClubActivityAnalysis.Analyze(club, entries, Today);

        report.ParticipationShare.Should().Be(0.25);
    }

    [Fact]
    public void Competition_counts_in_the_activity_like_an_outing()
    {
        var club = CreateClubWithThreeMembers();
        List<ChronicleEntry> entries =
        [
            EntryOn(club, Today, [WellKnownUsers.Explorer]),
            new(club.Id, club.OwnerId, null,
                new ChronicleEntryDetails("Orijentiring", Today, "Iriški venac", "Trka orijentiringa.", [], [WellKnownUsers.Explorer],
                    new EntryKindAndPlacement(EntryKind.Competition, Placement.FirstPlace)))
        ];

        var report = ClubActivityAnalysis.Analyze(club, entries, Today);

        report.TotalOutings.Should().Be(2);
        report.OutingsInLastThreeMonths.Should().Be(2);
        report.MostActiveMembers.Should().BeEquivalentTo([new ActiveMember(WellKnownUsers.Explorer, 2)]);
    }
}
