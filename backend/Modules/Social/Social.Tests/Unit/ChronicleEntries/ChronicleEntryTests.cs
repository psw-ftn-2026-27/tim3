using FluentAssertions;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Social.Domain.ChronicleEntries;
using Xunit;

namespace Social.Tests.Unit.ChronicleEntries;

public class ChronicleEntryTests
{
    private static readonly Guid ClubId = Guid.NewGuid();
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);
    private static readonly DateOnly LastWeek = Today.AddDays(-7);

    private static ChronicleEntry CreateEntry(string title, DateOnly outingDate, string place, string description,
        List<string> images, List<Guid> participantIds) =>
        new(ClubId, WellKnownUsers.Explorer, title, outingDate, place, description, images, participantIds);

    private static List<string> CreateImages(int count) =>
        Enumerable.Range(1, count).Select(number => $"/api/media/images/izlazak-{number}.jpg").ToList();

    [Theory]
    [InlineData("", "Stražilovo", "Šetnja do Stražilova.")]
    [InlineData("   ", "Stražilovo", "Šetnja do Stražilova.")]
    [InlineData("Prolećna šetnja", "", "Šetnja do Stražilova.")]
    [InlineData("Prolećna šetnja", "   ", "Šetnja do Stražilova.")]
    [InlineData("Prolećna šetnja", "Stražilovo", "")]
    [InlineData("Prolećna šetnja", "Stražilovo", "   ")]
    public void New_entry_requires_a_title_a_place_and_a_description(string title, string place, string description)
    {
        var creation = () => CreateEntry(title, LastWeek, place, description, [], [WellKnownUsers.Explorer]);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void New_entry_requires_the_date_of_the_outing()
    {
        var creation = () => CreateEntry("Prolećna šetnja", default, "Stražilovo", "Šetnja do Stražilova.", [], [WellKnownUsers.Explorer]);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void New_entry_cannot_have_six_images()
    {
        var creation = () => CreateEntry("Prolećna šetnja", LastWeek, "Stražilovo", "Šetnja do Stražilova.", CreateImages(6), [WellKnownUsers.Explorer]);

        creation.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    public void New_entry_has_up_to_five_images(int imageCount)
    {
        var entry = CreateEntry("Prolećna šetnja", LastWeek, "Stražilovo", "Šetnja do Stražilova.", CreateImages(imageCount), [WellKnownUsers.Explorer]);

        entry.Images.Should().HaveCount(imageCount);
    }

    [Fact]
    public void New_entry_requires_a_participant()
    {
        var creation = () => CreateEntry("Prolećna šetnja", LastWeek, "Stražilovo", "Šetnja do Stražilova.", [], []);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void New_entry_cannot_record_an_outing_in_the_future()
    {
        var creation = () => CreateEntry("Prolećna šetnja", Today.AddDays(1), "Stražilovo", "Šetnja do Stražilova.", [], [WellKnownUsers.Explorer]);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void New_entry_records_an_outing_held_today()
    {
        var entry = CreateEntry("Prolećna šetnja", Today, "Stražilovo", "Šetnja do Stražilova.", [], [WellKnownUsers.Explorer]);

        entry.OutingDate.Should().Be(Today);
    }

    [Fact]
    public void Update_with_invalid_values_is_rejected_and_the_entry_is_unchanged()
    {
        var entry = CreateEntry("Prolećna šetnja", LastWeek, "Stražilovo", "Šetnja do Stražilova.", [], [WellKnownUsers.Explorer]);

        var update = () => entry.Update("Izmenjena šetnja", LastWeek, "Stražilovo", "Šetnja do Stražilova.", [], []);

        update.Should().Throw<DomainException>();
        entry.Title.Should().Be("Prolećna šetnja");
    }
}
