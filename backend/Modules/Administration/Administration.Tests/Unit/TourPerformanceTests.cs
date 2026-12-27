using Administration.Core.Analytics;
using Exploration.Contracts;
using FluentAssertions;
using Payment.Contracts;
using Xunit;

namespace Administration.Tests.Unit;

public class TourPerformanceTests
{
    [Fact]
    public void Completion_percentage_is_the_share_of_users_who_completed_the_tour_among_those_who_started_it()
    {
        var performance = CreatePerformance(startedUsers: 4, completedUsers: 3);

        performance.CompletionPercent.Should().Be(75);
    }

    [Fact]
    public void Tour_nobody_started_has_no_completion_percentage()
    {
        var performance = CreatePerformance(startedUsers: 0, completedUsers: 0);

        performance.CompletionPercent.Should().BeNull();
    }

    private static TourPerformance CreatePerformance(int startedUsers, int completedUsers)
    {
        var tourId = Guid.NewGuid();
        return new TourPerformance(
            new TourRunCounts(tourId, "City walk", TourPublicationStatus.Published, startedUsers, completedUsers),
            new TourSales(tourId, 0, 0));
    }
}
