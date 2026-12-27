using FluentAssertions;
using Shared.Domain.Exceptions;
using Social.Domain.Profiles;
using Xunit;

namespace Social.Tests.Unit.Profiles;

public class BioTests
{
    [Fact]
    public void Bio_longer_than_the_limit_is_rejected()
    {
        var tooLong = new string('a', Bio.MaxLength + 1);

        var creating = () => new Bio(tooLong, ProfileVisibility.Everyone);

        creating.Should().Throw<DomainException>();
    }

    [Fact]
    public void Empty_bio_is_accepted()
    {
        var bio = new Bio(string.Empty, ProfileVisibility.Everyone);

        bio.Text.Should().BeEmpty();
    }
}
