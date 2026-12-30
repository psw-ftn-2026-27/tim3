using FluentAssertions;
using Identity.Core;
using Xunit;

namespace Identity.Tests.Unit;

public sealed class ApplicationUserTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Only_an_account_with_a_confirmed_address_can_be_linked_to_Google(bool emailConfirmed)
    {
        var user = new ApplicationUser { Email = "traveler@gmail.com", EmailConfirmed = emailConfirmed };

        var canBeLinked = user.CanBeLinkedToGoogle();

        canBeLinked.Should().Be(emailConfirmed);
    }
}
