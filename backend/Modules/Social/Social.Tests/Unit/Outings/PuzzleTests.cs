using FluentAssertions;
using Shared.Domain.Exceptions;
using Social.Domain.Outings;
using Xunit;

namespace Social.Tests.Unit.Outings;

public class PuzzleTests
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Puzzle_requires_a_text(string text)
    {
        var creation = () => new Puzzle(PuzzleKind.Riddle, text, ["kula"]);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Puzzle_requires_an_accepted_answer()
    {
        var creation = () => new Puzzle(PuzzleKind.Riddle, "Visoka sam, a nisam drvo.", []);

        creation.Should().Throw<DomainException>();
    }
}
