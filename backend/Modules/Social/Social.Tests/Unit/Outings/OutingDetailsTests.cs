using FluentAssertions;
using Shared.Domain.Exceptions;
using Social.Domain.Outings;
using Xunit;

namespace Social.Tests.Unit.Outings;

public class OutingDetailsTests
{
    private static readonly DateOnly Departure = new(2026, 12, 31);
    private static readonly TimeOnly Gathering = new(9, 0);

    [Theory]
    [InlineData("", "Kod Gradske kuće", "Udobne cipele", "Vrdnička kula")]
    [InlineData("   ", "Kod Gradske kuće", "Udobne cipele", "Vrdnička kula")]
    [InlineData("Tajni izlazak", "", "Udobne cipele", "Vrdnička kula")]
    [InlineData("Tajni izlazak", "   ", "Udobne cipele", "Vrdnička kula")]
    [InlineData("Tajni izlazak", "Kod Gradske kuće", "", "Vrdnička kula")]
    [InlineData("Tajni izlazak", "Kod Gradske kuće", "   ", "Vrdnička kula")]
    [InlineData("Tajni izlazak", "Kod Gradske kuće", "Udobne cipele", "")]
    [InlineData("Tajni izlazak", "Kod Gradske kuće", "Udobne cipele", "   ")]
    public void Details_require_a_title_a_meeting_place_what_to_bring_and_a_destination(string title, string meetingPlace, string whatToBring, string destination)
    {
        var creation = () => new OutingDetails(title, Departure, meetingPlace, Gathering, whatToBring, destination);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Details_require_a_departure_date()
    {
        var creation = () => new OutingDetails("Tajni izlazak", default, "Kod Gradske kuće", Gathering, "Udobne cipele", "Vrdnička kula");

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Details_require_a_gathering_time()
    {
        var creation = () => new OutingDetails("Tajni izlazak", Departure, "Kod Gradske kuće", null, "Udobne cipele", "Vrdnička kula");

        creation.Should().Throw<DomainException>();
    }
}
