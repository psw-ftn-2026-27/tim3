using FluentAssertions;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Social.Domain.Outings;
using Xunit;

namespace Social.Tests.Unit.Outings;

public class OutingTests
{
    private static readonly DateOnly Today = new(2026, 12, 28);

    private static OutingDetails CreateDetails(DateOnly departure) =>
        new("Tajni izlazak", departure, "Kod Gradske kuće", new TimeOnly(9, 0), "Udobne cipele", "Vrdnička kula");

    private static OutingParcel CreateParcel(DateOnly day) =>
        new(day, new Puzzle(PuzzleKind.Question, "Koliko kula ima tvrđava?", ["dve"]));

    private static List<OutingParcel> CreateParcels(int dayCount) =>
        Enumerable.Range(0, dayCount).Select(offset => CreateParcel(Today.AddDays(offset))).ToList();

    private static Outing CreateOutingInThreeDays() =>
        new(Guid.NewGuid(), WellKnownUsers.Explorer, CreateDetails(Today.AddDays(3)), CreateParcels(3), Today);

    [Theory]
    [InlineData(2)]
    [InlineData(8)]
    public void Outing_departing_outside_three_to_seven_days_from_today_is_rejected(int daysAhead)
    {
        var creation = () => new Outing(Guid.NewGuid(), WellKnownUsers.Explorer, CreateDetails(Today.AddDays(daysAhead)), CreateParcels(daysAhead), Today);

        creation.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(3)]
    [InlineData(7)]
    public void Outing_departing_three_to_seven_days_from_today_is_scheduled(int daysAhead)
    {
        var outing = new Outing(Guid.NewGuid(), WellKnownUsers.Explorer, CreateDetails(Today.AddDays(daysAhead)), CreateParcels(daysAhead), Today);

        outing.Details.DepartureDate.Should().Be(Today.AddDays(daysAhead));
    }

    [Fact]
    public void Outing_in_three_days_with_three_parcels_has_one_parcel_for_each_day_from_today()
    {
        var outing = new Outing(Guid.NewGuid(), WellKnownUsers.Explorer, CreateDetails(Today.AddDays(3)), CreateParcels(3), Today);

        outing.Parcels.Select(parcel => parcel.Day).Should().Equal(Today, Today.AddDays(1), Today.AddDays(2));
    }

    [Theory]
    [InlineData(2)]
    [InlineData(4)]
    public void Outing_in_three_days_with_a_parcel_too_few_or_too_many_is_rejected(int parcelCount)
    {
        var creation = () => new Outing(Guid.NewGuid(), WellKnownUsers.Explorer, CreateDetails(Today.AddDays(3)), CreateParcels(parcelCount), Today);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Outing_with_two_parcels_for_the_same_day_is_rejected()
    {
        var parcels = new List<OutingParcel> { CreateParcel(Today), CreateParcel(Today.AddDays(1)), CreateParcel(Today.AddDays(1)) };

        var creation = () => new Outing(Guid.NewGuid(), WellKnownUsers.Explorer, CreateDetails(Today.AddDays(3)), parcels, Today);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Outing_is_cancelled_the_day_before_departure()
    {
        var outing = CreateOutingInThreeDays();

        outing.Cancel(Today.AddDays(2));

        outing.IsCancelled.Should().BeTrue();
    }

    [Fact]
    public void Outing_cannot_be_cancelled_on_the_departure_day()
    {
        var outing = CreateOutingInThreeDays();

        var cancellation = () => outing.Cancel(Today.AddDays(3));

        cancellation.Should().Throw<DomainException>();
        outing.IsCancelled.Should().BeFalse();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Parcel_of_today_or_of_a_past_day_is_unlocked(int dayOffset)
    {
        var outing = CreateOutingInThreeDays();

        var isUnlocked = outing.IsParcelUnlockedOn(Today.AddDays(dayOffset), Today.AddDays(1));

        isUnlocked.Should().BeTrue();
    }

    [Theory]
    [InlineData(2)]
    [InlineData(-1)]
    public void Parcel_of_tomorrow_or_of_a_day_without_a_parcel_is_locked(int dayOffset)
    {
        var outing = CreateOutingInThreeDays();

        var isUnlocked = outing.IsParcelUnlockedOn(Today.AddDays(dayOffset), Today.AddDays(1));

        isUnlocked.Should().BeFalse();
    }

    [Fact]
    public void Outing_accepts_answers_the_day_before_departure()
    {
        var outing = CreateOutingInThreeDays();

        var acceptsAnswers = outing.AcceptsAnswersOn(Today.AddDays(2));

        acceptsAnswers.Should().BeTrue();
    }

    [Fact]
    public void Outing_does_not_accept_answers_on_the_departure_day()
    {
        var outing = CreateOutingInThreeDays();

        var acceptsAnswers = outing.AcceptsAnswersOn(Today.AddDays(3));

        acceptsAnswers.Should().BeFalse();
    }

    [Fact]
    public void Cancelled_outing_does_not_accept_answers()
    {
        var outing = CreateOutingInThreeDays();
        outing.Cancel(Today);

        var acceptsAnswers = outing.AcceptsAnswersOn(Today);

        acceptsAnswers.Should().BeFalse();
    }

    [Fact]
    public void Cancelled_outing_does_not_reveal_its_destination_even_on_the_departure_day()
    {
        var outing = CreateOutingInThreeDays();
        outing.Cancel(Today);

        var isRevealed = outing.IsDestinationRevealedOn(Today.AddDays(3));

        isRevealed.Should().BeFalse();
    }
}
