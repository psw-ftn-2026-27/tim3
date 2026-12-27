using Administration.Core.Analytics;
using Exploration.Contracts;
using FluentAssertions;
using Payment.Contracts;
using Shared.Domain.Exceptions;
using Xunit;

namespace Administration.Tests.Unit;

public class TourSearchCriteriaTests
{
    [Theory]
    [InlineData(-1, null, false)]
    [InlineData(0, null, true)]
    [InlineData(null, -0.1, false)]
    [InlineData(null, 0.0, true)]
    [InlineData(null, 100.0, true)]
    [InlineData(null, 100.1, false)]
    public void Lowest_revenue_must_not_be_negative_and_lowest_percentage_must_be_from_0_to_100(
        int? minRevenueInEc, double? minCompletionPercent, bool isAllowed)
    {
        var create = () => new TourSearchCriteria(
            minRevenueInEc, minCompletionPercent, TourSortColumn.Revenue, descending: true);

        if (isAllowed)
        {
            create.Should().NotThrow();
        }
        else
        {
            create.Should().Throw<DomainException>();
        }
    }

    [Theory]
    [InlineData(0.0, false)]
    [InlineData(null, true)]
    public void Tour_without_a_percentage_is_left_out_only_when_a_lowest_percentage_is_given(
        double? minCompletionPercent, bool isFound)
    {
        var neverStarted = CreateTour("Never started", startedUsers: 0, completedUsers: 0);
        var neverCompleted = CreateTour("Never completed", startedUsers: 1, completedUsers: 0);
        var criteria = new TourSearchCriteria(null, minCompletionPercent, TourSortColumn.Revenue, descending: true);

        var found = criteria.Apply([neverStarted, neverCompleted]);

        found.Should().Contain(neverCompleted);
        found.Contains(neverStarted).Should().Be(isFound);
    }

    [Theory]
    [InlineData(true, "Completed", "Half completed", "Never started")]
    [InlineData(false, "Half completed", "Completed", "Never started")]
    public void Tour_without_a_percentage_is_last_in_both_directions(bool descending, params string[] expectedNames)
    {
        var neverStarted = CreateTour("Never started", startedUsers: 0, completedUsers: 0);
        var halfCompleted = CreateTour("Half completed", startedUsers: 2, completedUsers: 1);
        var completed = CreateTour("Completed", startedUsers: 2, completedUsers: 2);
        var criteria = new TourSearchCriteria(null, null, TourSortColumn.CompletionPercent, descending);

        var found = criteria.Apply([neverStarted, halfCompleted, completed]);

        found.Select(tour => tour.Name).Should().Equal(expectedNames);
    }

    [Fact]
    public void Tours_with_the_same_value_are_ordered_by_name_and_then_by_id()
    {
        var bridges = CreateTour("Bridges", id: 1);
        var firstCastle = CreateTour("Castle", id: 2);
        var secondCastle = CreateTour("Castle", id: 3);
        var criteria = new TourSearchCriteria(null, null, TourSortColumn.SoldTours, descending: true);

        var found = criteria.Apply([secondCastle, firstCastle, bridges]);

        found.Should().Equal(bridges, firstCastle, secondCastle);
    }

    private static TourPerformance CreateTour(string name, int startedUsers = 1, int completedUsers = 1, int id = 1)
    {
        var tourId = new Guid(id, 0, 0, new byte[8]);
        return new TourPerformance(
            new TourRunCounts(tourId, name, TourPublicationStatus.Published, startedUsers, completedUsers),
            new TourSales(tourId, 10, 1));
    }
}
