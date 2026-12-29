using FluentAssertions;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Social.Domain.ChronicleEntries;
using Social.Domain.Clubs;
using Xunit;

namespace Social.Tests.Unit.ChronicleEntries;

public class ChronicleRecordingTests
{
    private static readonly DateOnly LastWeek = ChronicleEntryDetails.TodayInSerbia().AddDays(-7);

    // Explorer owns the club, SecondExplorer and FourthExplorer are moderators, ThirdExplorer is a regular member.
    private static Club CreateClubWithModeratorsAndAMember()
    {
        var club = new Club(WellKnownUsers.Explorer, "Šetači", "Klub ljubitelja šetnji.", ["/api/media/images/setaci.jpg"]);
        club.Invite(WellKnownUsers.Explorer, WellKnownUsers.SecondExplorer);
        club.AcceptInvitation(WellKnownUsers.SecondExplorer);
        club.PromoteToModerator(WellKnownUsers.Explorer, WellKnownUsers.SecondExplorer);
        club.Invite(WellKnownUsers.Explorer, WellKnownUsers.FourthExplorer);
        club.AcceptInvitation(WellKnownUsers.FourthExplorer);
        club.PromoteToModerator(WellKnownUsers.Explorer, WellKnownUsers.FourthExplorer);
        club.Invite(WellKnownUsers.Explorer, WellKnownUsers.ThirdExplorer);
        club.AcceptInvitation(WellKnownUsers.ThirdExplorer);
        return club;
    }

    private static ChronicleEntry RecordBy(Club club, Guid authorId, List<Guid> participantIds) =>
        ChronicleRecording.Record(club, authorId, null,
            new ChronicleEntryDetails("Prolećna šetnja", LastWeek, "Stražilovo", "Šetnja do Stražilova.", [], participantIds, new EntryKindAndPlacement(EntryKind.Outing, null)));

    private static void EditBy(Club club, ChronicleEntry entry, Guid userId, List<Guid> participantIds) =>
        ChronicleRecording.Edit(club, entry, userId,
            new ChronicleEntryDetails("Izmenjena šetnja", LastWeek, "Stražilovo", "Šetnja do Stražilova.", [], participantIds, new EntryKindAndPlacement(EntryKind.Outing, null)));

    [Fact]
    public void Member_who_is_neither_owner_nor_moderator_cannot_record_an_outing()
    {
        var club = CreateClubWithModeratorsAndAMember();

        var recording = () => RecordBy(club, WellKnownUsers.ThirdExplorer, [WellKnownUsers.ThirdExplorer]);

        recording.Should().Throw<NotFoundException>();
    }

    [Fact]
    public void Outing_with_a_participant_who_is_not_a_member_is_not_recorded()
    {
        var club = CreateClubWithModeratorsAndAMember();

        var recording = () => RecordBy(club, WellKnownUsers.SecondExplorer, [WellKnownUsers.ThirdExplorer, WellKnownUsers.FifthExplorer]);

        recording.Should().Throw<DomainException>();
    }

    [Fact]
    public void Editing_keeps_a_former_member_who_is_already_a_participant()
    {
        var club = CreateClubWithModeratorsAndAMember();
        var entry = RecordBy(club, WellKnownUsers.SecondExplorer, [WellKnownUsers.ThirdExplorer]);
        club.RemoveMember(WellKnownUsers.Explorer, WellKnownUsers.ThirdExplorer);

        EditBy(club, entry, WellKnownUsers.SecondExplorer, [WellKnownUsers.ThirdExplorer, WellKnownUsers.FourthExplorer]);

        entry.Details.ParticipantIds.Should().BeEquivalentTo([WellKnownUsers.ThirdExplorer, WellKnownUsers.FourthExplorer]);
    }

    [Fact]
    public void Editing_rejects_a_newly_added_participant_who_is_not_a_member()
    {
        var club = CreateClubWithModeratorsAndAMember();
        var entry = RecordBy(club, WellKnownUsers.SecondExplorer, [WellKnownUsers.ThirdExplorer]);

        var edit = () => EditBy(club, entry, WellKnownUsers.SecondExplorer, [WellKnownUsers.ThirdExplorer, WellKnownUsers.FifthExplorer]);

        edit.Should().Throw<DomainException>();
        entry.Details.ParticipantIds.Should().BeEquivalentTo([WellKnownUsers.ThirdExplorer]);
    }

    [Fact]
    public void Author_who_lost_the_role_cannot_edit_their_entry()
    {
        var club = CreateClubWithModeratorsAndAMember();
        var entry = RecordBy(club, WellKnownUsers.SecondExplorer, [WellKnownUsers.ThirdExplorer]);
        club.RemoveMember(WellKnownUsers.Explorer, WellKnownUsers.SecondExplorer);

        var edit = () => EditBy(club, entry, WellKnownUsers.SecondExplorer, [WellKnownUsers.ThirdExplorer]);

        edit.Should().Throw<NotFoundException>();
        entry.Details.Title.Should().Be("Prolećna šetnja");
    }

    [Fact]
    public void Author_who_lost_the_role_cannot_delete_their_entry()
    {
        var club = CreateClubWithModeratorsAndAMember();
        var entry = RecordBy(club, WellKnownUsers.SecondExplorer, [WellKnownUsers.ThirdExplorer]);
        club.RemoveMember(WellKnownUsers.Explorer, WellKnownUsers.SecondExplorer);

        var deletion = () => ChronicleRecording.EnsureCanBeDeletedBy(club, entry, WellKnownUsers.SecondExplorer);

        deletion.Should().Throw<NotFoundException>();
    }

    [Fact]
    public void Another_moderator_cannot_edit_someone_elses_entry()
    {
        var club = CreateClubWithModeratorsAndAMember();
        var entry = RecordBy(club, WellKnownUsers.SecondExplorer, [WellKnownUsers.ThirdExplorer]);

        var edit = () => EditBy(club, entry, WellKnownUsers.FourthExplorer, [WellKnownUsers.ThirdExplorer]);

        edit.Should().Throw<NotFoundException>();
        entry.Details.Title.Should().Be("Prolećna šetnja");
    }

    [Fact]
    public void Owner_can_delete_the_entry_of_an_author_who_no_longer_has_a_role()
    {
        var club = CreateClubWithModeratorsAndAMember();
        var entry = RecordBy(club, WellKnownUsers.SecondExplorer, [WellKnownUsers.ThirdExplorer]);
        club.RemoveMember(WellKnownUsers.Explorer, WellKnownUsers.SecondExplorer);

        var deletion = () => ChronicleRecording.EnsureCanBeDeletedBy(club, entry, WellKnownUsers.Explorer);

        deletion.Should().NotThrow();
    }

    [Fact]
    public void Owner_cannot_delete_the_entry_of_an_author_who_is_still_a_moderator()
    {
        var club = CreateClubWithModeratorsAndAMember();
        var entry = RecordBy(club, WellKnownUsers.SecondExplorer, [WellKnownUsers.ThirdExplorer]);

        var deletion = () => ChronicleRecording.EnsureCanBeDeletedBy(club, entry, WellKnownUsers.Explorer);

        deletion.Should().Throw<NotFoundException>();
    }
}
