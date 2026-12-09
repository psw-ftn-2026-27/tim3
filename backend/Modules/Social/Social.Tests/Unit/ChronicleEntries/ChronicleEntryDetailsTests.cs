using FluentAssertions;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Social.Domain.ChronicleEntries;
using Xunit;

namespace Social.Tests.Unit.ChronicleEntries;

public class ChronicleEntryDetailsTests
{
    private static readonly DateOnly Today = ChronicleEntryDetails.TodayInSerbia();
    private static readonly DateOnly LastWeek = Today.AddDays(-7);

    private static List<string> CreateImages(int count) =>
        Enumerable.Range(1, count).Select(number => $"/api/media/images/izlazak-{number}.jpg").ToList();

    [Theory]
    [InlineData("", "Stražilovo", "Šetnja do Stražilova.")]
    [InlineData("   ", "Stražilovo", "Šetnja do Stražilova.")]
    [InlineData("Prolećna šetnja", "", "Šetnja do Stražilova.")]
    [InlineData("Prolećna šetnja", "   ", "Šetnja do Stražilova.")]
    [InlineData("Prolećna šetnja", "Stražilovo", "")]
    [InlineData("Prolećna šetnja", "Stražilovo", "   ")]
    public void Details_require_a_title_a_place_and_a_description(string title, string place, string description)
    {
        var creation = () => new ChronicleEntryDetails(title, LastWeek, place, description, [], [WellKnownUsers.Explorer], EntryKind.Outing, null);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Details_require_the_date_of_the_outing()
    {
        var creation = () => new ChronicleEntryDetails("Prolećna šetnja", default, "Stražilovo", "Šetnja do Stražilova.", [], [WellKnownUsers.Explorer], EntryKind.Outing, null);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Details_cannot_have_six_images()
    {
        var creation = () => new ChronicleEntryDetails("Prolećna šetnja", LastWeek, "Stražilovo", "Šetnja do Stražilova.", CreateImages(6), [WellKnownUsers.Explorer], EntryKind.Outing, null);

        creation.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    public void Details_have_up_to_five_images(int imageCount)
    {
        var details = new ChronicleEntryDetails("Prolećna šetnja", LastWeek, "Stražilovo", "Šetnja do Stražilova.", CreateImages(imageCount), [WellKnownUsers.Explorer], EntryKind.Outing, null);

        details.Images.Should().HaveCount(imageCount);
    }

    [Fact]
    public void Details_require_a_participant()
    {
        var creation = () => new ChronicleEntryDetails("Prolećna šetnja", LastWeek, "Stražilovo", "Šetnja do Stražilova.", [], [], EntryKind.Outing, null);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Details_without_a_list_of_images_or_participants_are_rejected()
    {
        var withoutImages = () => new ChronicleEntryDetails("Prolećna šetnja", LastWeek, "Stražilovo", "Šetnja do Stražilova.", null, [WellKnownUsers.Explorer], EntryKind.Outing, null);
        var withoutParticipants = () => new ChronicleEntryDetails("Prolećna šetnja", LastWeek, "Stražilovo", "Šetnja do Stražilova.", [], null, EntryKind.Outing, null);

        withoutImages.Should().Throw<DomainException>();
        withoutParticipants.Should().Throw<DomainException>();
    }

    [Fact]
    public void Details_cannot_record_an_outing_in_the_future()
    {
        var creation = () => new ChronicleEntryDetails("Prolećna šetnja", Today.AddDays(1), "Stražilovo", "Šetnja do Stražilova.", [], [WellKnownUsers.Explorer], EntryKind.Outing, null);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Details_record_an_outing_held_today_in_serbia()
    {
        var details = new ChronicleEntryDetails("Prolećna šetnja", Today, "Stražilovo", "Šetnja do Stražilova.", [], [WellKnownUsers.Explorer], EntryKind.Outing, null);

        details.OutingDate.Should().Be(Today);
    }

    [Fact]
    public void Competition_without_a_placement_cannot_be_recorded()
    {
        var creation = () => new ChronicleEntryDetails("Orijentiring", LastWeek, "Iriški venac", "Trka orijentiringa.", [], [WellKnownUsers.Explorer], EntryKind.Competition, null);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Outing_with_a_placement_cannot_be_recorded()
    {
        var creation = () => new ChronicleEntryDetails("Prolećna šetnja", LastWeek, "Stražilovo", "Šetnja do Stražilova.", [], [WellKnownUsers.Explorer], EntryKind.Outing, Placement.FirstPlace);

        creation.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(7, null)]
    [InlineData((int)EntryKind.Competition, 9)]
    public void Kind_or_placement_that_does_not_exist_is_rejected(int kind, int? placement)
    {
        var creation = () => new ChronicleEntryDetails("Orijentiring", LastWeek, "Iriški venac", "Trka orijentiringa.", [], [WellKnownUsers.Explorer], (EntryKind)kind, (Placement?)placement);

        creation.Should().Throw<DomainException>();
    }
}
