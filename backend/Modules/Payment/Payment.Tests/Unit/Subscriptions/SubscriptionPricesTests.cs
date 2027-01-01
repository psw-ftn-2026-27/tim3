using FluentAssertions;
using Payment.Domain.Subscriptions;
using Shared.Domain.Exceptions;
using Xunit;

namespace Payment.Tests.Unit.Subscriptions;

public sealed class SubscriptionPricesTests
{
    [Theory]
    [InlineData(150, 150)]
    [InlineData(160, 150)]
    public void Prices_where_rare_is_not_cheaper_than_epic_are_refused(int rare, int epic)
    {
        var prices = new SubscriptionPrices(50, 150);

        var change = () => prices.Change(rare, epic);

        change.Should().Throw<DomainException>();
        (prices.RareInEc, prices.EpicInEc).Should().Be((50, 150));
    }

    [Fact]
    public void A_price_of_0_is_refused()
    {
        var prices = new SubscriptionPrices(50, 150);

        var change = () => prices.Change(0, 150);

        change.Should().Throw<DomainException>();
        prices.RareInEc.Should().Be(50);
    }
}
