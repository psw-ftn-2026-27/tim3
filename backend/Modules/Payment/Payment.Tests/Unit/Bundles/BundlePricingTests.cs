using FluentAssertions;
using Payment.Domain.Bundles;
using Xunit;

namespace Payment.Tests.Unit.Bundles;

public class BundlePricingTests
{
    [Fact]
    public void A_buyer_who_owns_no_tours_pays_the_regular_bundle_price()
    {
        var price = BundlePricing.Personalize(30, []);

        price.Should().Be(30);
    }

    [Fact]
    public void A_buyer_receives_credit_for_every_owned_tour()
    {
        var price = BundlePricing.Personalize(30, [5, 9]);

        price.Should().Be(16);
    }

    [Fact]
    public void Owned_tour_credit_cannot_make_the_bundle_price_negative()
    {
        var price = BundlePricing.Personalize(30, [int.MaxValue, 15]);

        price.Should().Be(0);
    }
}
