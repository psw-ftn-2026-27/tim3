using FluentAssertions;
using Games.Domain.SocialChallenges;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.SocialChallenges;

public class CompletionTests
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Completion_requires_an_end_message(string endMessage)
    {
        var creation = () => new Completion(300, endMessage);

        creation.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(20001)]
    public void Experience_is_between_zero_and_twenty_thousand(int experienceGained)
    {
        var creation = () => new Completion(experienceGained, "Bravo!");

        creation.Should().Throw<DomainException>();
    }
}
