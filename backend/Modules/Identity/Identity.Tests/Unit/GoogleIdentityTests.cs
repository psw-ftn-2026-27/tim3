using FluentAssertions;
using Identity.Core;
using Shared.Domain.Exceptions;
using Xunit;

namespace Identity.Tests.Unit;

public sealed class GoogleIdentityTests
{
    [Fact]
    public void Address_that_Google_has_not_confirmed_is_rejected()
    {
        var create = () => new GoogleIdentity("google-id", "traveler@gmail.com", false);

        create.Should().Throw<DomainException>();
    }
}
