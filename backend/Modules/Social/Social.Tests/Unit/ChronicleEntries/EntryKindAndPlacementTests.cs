using FluentAssertions;
using Shared.Domain.Exceptions;
using Social.Domain.ChronicleEntries;
using Xunit;

namespace Social.Tests.Unit.ChronicleEntries;

public class EntryKindAndPlacementTests
{
    [Fact]
    public void Competition_without_a_placement_cannot_be_recorded()
    {
        var creation = () => new EntryKindAndPlacement(EntryKind.Competition, null);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Outing_with_a_placement_cannot_be_recorded()
    {
        var creation = () => new EntryKindAndPlacement(EntryKind.Outing, Placement.FirstPlace);

        creation.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(7, null)]
    [InlineData((int)EntryKind.Competition, 9)]
    public void Kind_or_placement_that_does_not_exist_is_rejected(int kind, int? placement)
    {
        var creation = () => new EntryKindAndPlacement((EntryKind)kind, (Placement?)placement);

        creation.Should().Throw<DomainException>();
    }
}
