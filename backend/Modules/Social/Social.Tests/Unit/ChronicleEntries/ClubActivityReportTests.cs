using FluentAssertions;
using Social.Domain.ChronicleEntries;
using Xunit;

namespace Social.Tests.Unit.ChronicleEntries;

public class ClubActivityReportTests
{
    private static ClubActivityReport ReportWith(int outingsInLastThreeMonths, double participationShare) =>
        new(outingsInLastThreeMonths, outingsInLastThreeMonths, 1, [], null, participationShare);

    [Fact]
    public void Club_with_three_recent_outings_and_half_of_the_members_taking_part_is_active()
    {
        var report = ReportWith(3, 0.5);

        var rating = report.Rating;

        rating.Should().Be(ActivityRating.Active);
    }

    [Fact]
    public void Club_with_two_recent_outings_and_every_member_taking_part_is_moderately_active()
    {
        var report = ReportWith(2, 1);

        var rating = report.Rating;

        rating.Should().Be(ActivityRating.ModeratelyActive);
    }

    [Fact]
    public void Club_with_three_recent_outings_and_less_than_half_of_the_members_taking_part_is_moderately_active()
    {
        var report = ReportWith(3, 0.49);

        var rating = report.Rating;

        rating.Should().Be(ActivityRating.ModeratelyActive);
    }

    [Fact]
    public void Club_without_an_outing_in_the_last_three_months_is_inactive()
    {
        var report = ReportWith(0, 0);

        var rating = report.Rating;

        rating.Should().Be(ActivityRating.Inactive);
    }
}
