using FluentAssertions;
using Payment.Domain.Bundles;
using Shared.Domain.Exceptions;
using Xunit;

namespace Payment.Tests.Unit.Bundles;

public class BundleSearchAreaTests
{
    [Fact]
    public void A_bundle_matches_if_at_least_one_tour_starts_inside_the_radius()
    {
        var area = BundleSearchArea.FromOptionalFilter(0, 0, 100_000)!;

        var matches = area.ContainsAny([(0, 1), (0, 0.5)]);

        matches.Should().BeTrue();
    }

    [Fact]
    public void A_bundle_does_not_match_if_every_tour_starts_outside_the_radius()
    {
        var area = BundleSearchArea.FromOptionalFilter(0, 0, 100_000)!;

        var matches = area.ContainsAny([(0, 1), (1, 0)]);

        matches.Should().BeFalse();
    }

    [Fact]
    public void A_tour_on_the_boundary_matches()
    {
        var halfEarthCircumferenceInMetres = Math.PI * 6_371_000;
        var area = BundleSearchArea.FromOptionalFilter(0, 0, halfEarthCircumferenceInMetres)!;

        var matches = area.ContainsAny([(0, 180)]);

        matches.Should().BeTrue();
    }

    [Theory]
    [InlineData(-91d, 0d, 100d)]
    [InlineData(0d, 181d, 100d)]
    [InlineData(double.NaN, 0d, 100d)]
    [InlineData(0d, 0d, 0d)]
    [InlineData(0d, 0d, double.PositiveInfinity)]
    [InlineData(0d, null, 100d)]
    public void An_invalid_or_incomplete_location_filter_is_rejected(double? latitude, double? longitude, double? radius)
    {
        Action search = () => BundleSearchArea.FromOptionalFilter(latitude, longitude, radius);

        search.Should().Throw<DomainException>();
    }
}
