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

    [Theory]
    [InlineData("AJFELOV TORANJ")]
    [InlineData("ajfelovtoranj")]
    [InlineData("Djakovo")]
    public void Answer_is_accepted_regardless_of_letter_case_diacritics_and_spaces(string answer)
    {
        var puzzle = new Puzzle(PuzzleKind.Question, "Gde smo?", ["Ajfelov toranj", "Đakovo"]);

        var isAccepted = puzzle.Accepts(answer);

        isAccepted.Should().BeTrue();
    }

    [Fact]
    public void Different_answer_is_not_accepted()
    {
        var puzzle = new Puzzle(PuzzleKind.Question, "Gde smo?", ["Ajfelov toranj", "Đakovo"]);

        var isAccepted = puzzle.Accepts("Akvadukt");

        isAccepted.Should().BeFalse();
    }
}
