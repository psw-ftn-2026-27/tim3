using FluentAssertions;
using Games.Domain.Quizzes;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.Quizzes;

public class QuizDetailsTests
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Quiz_details_require_a_title(string title)
    {
        var creation = () => new QuizDetails(title, "Pitanja o tvrđavi.", 50);

        creation.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    [InlineData(5001)]
    public void Quiz_details_require_experience_points_from_one_to_five_thousand(int experiencePoints)
    {
        var creation = () => new QuizDetails("Petrovaradinska tvrđava", "Pitanja o tvrđavi.", experiencePoints);

        creation.Should().Throw<DomainException>();
    }
}
