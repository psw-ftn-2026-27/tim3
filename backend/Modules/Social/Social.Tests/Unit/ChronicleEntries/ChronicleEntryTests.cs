using FluentAssertions;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Social.Domain.ChronicleEntries;
using Xunit;

namespace Social.Tests.Unit.ChronicleEntries;

public class ChronicleEntryTests
{
    private static readonly DateOnly LastWeek = ChronicleEntryDetails.TodayInSerbia().AddDays(-7);

    private static ChronicleEntry CreateEntry(List<Guid> participantIds) =>
        new(Guid.NewGuid(), WellKnownUsers.Explorer, null,
            new ChronicleEntryDetails("Prolećna šetnja", LastWeek, "Stražilovo", "Šetnja do Stražilova.",
                ["/api/media/images/strazilovo-1.jpg"], participantIds, new EntryKindAndPlacement(EntryKind.Outing, null)));

    [Fact]
    public void Participant_removes_themselves_and_the_rest_of_the_entry_stays_the_same()
    {
        var entry = CreateEntry([WellKnownUsers.SecondExplorer, WellKnownUsers.ThirdExplorer]);

        entry.RemoveSelf(WellKnownUsers.ThirdExplorer);

        entry.Details.ParticipantIds.Should().Equal(WellKnownUsers.SecondExplorer);
        entry.Details.Title.Should().Be("Prolećna šetnja");
        entry.Details.OutingDate.Should().Be(LastWeek);
        entry.Details.Place.Should().Be("Stražilovo");
        entry.Details.Description.Should().Be("Šetnja do Stražilova.");
        entry.Details.Images.Should().Equal("/api/media/images/strazilovo-1.jpg");
    }

    [Fact]
    public void User_who_is_not_on_the_entry_cannot_remove_themselves_and_the_entry_stays_unchanged()
    {
        var entry = CreateEntry([WellKnownUsers.SecondExplorer, WellKnownUsers.ThirdExplorer]);

        var removal = () => entry.RemoveSelf(WellKnownUsers.FourthExplorer);

        removal.Should().Throw<NotFoundException>();
        entry.Details.ParticipantIds.Should().Equal(WellKnownUsers.SecondExplorer, WellKnownUsers.ThirdExplorer);
    }

    [Fact]
    public void Last_participant_removes_themselves_and_the_entry_is_left_without_participants()
    {
        var entry = CreateEntry([WellKnownUsers.ThirdExplorer]);

        entry.RemoveSelf(WellKnownUsers.ThirdExplorer);

        entry.Details.ParticipantIds.Should().BeEmpty();
    }

    [Fact]
    public void Participant_who_removes_themselves_from_a_competition_leaves_its_kind_and_placement_unchanged()
    {
        var entry = new ChronicleEntry(Guid.NewGuid(), WellKnownUsers.Explorer, null,
            new ChronicleEntryDetails("Orijentiring", LastWeek, "Iriški venac", "Trka orijentiringa.",
                [], [WellKnownUsers.SecondExplorer, WellKnownUsers.ThirdExplorer], new EntryKindAndPlacement(EntryKind.Competition, Placement.ThirdPlace)));

        entry.RemoveSelf(WellKnownUsers.ThirdExplorer);

        entry.Details.KindAndPlacement.Kind.Should().Be(EntryKind.Competition);
        entry.Details.KindAndPlacement.Placement.Should().Be(Placement.ThirdPlace);
    }
}
