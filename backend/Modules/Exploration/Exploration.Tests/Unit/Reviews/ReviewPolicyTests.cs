using Exploration.Domain.Reviews;
using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Unit.Reviews;

public class ReviewPolicyTests
{
    private static readonly GeoLocation Start = new(45.2500, 19.8500);

    private static Tour CreateTour(int keyPointCount)
    {
        var tour = new Tour(WellKnownUsers.Explorer, "Tura", "Opis ture.", TourDifficulty.Easy, ["grad"], new GroupSize(1, 5));
        var keyPoints = Enumerable.Range(1, keyPointCount)
            .Select(number => new KeyPoint($"Tačka {number}", "Opis tačke.", "/api/media/images/tacka.png", Start, null, false))
            .ToList();
        tour.DefineKeyPoints(keyPoints, new TourLength(1, false));
        return tour;
    }

    private static TourExecution CreateExecutionPast(Tour tour, int reachedKeyPoints)
    {
        var execution = new TourExecution(WellKnownUsers.Explorer, tour.Id, Start);
        foreach (var keyPoint in tour.KeyPoints.OrderBy(keyPoint => keyPoint.Order).Take(reachedKeyPoints))
        {
            execution.ReachKeyPoint(keyPoint.Id, false);
        }
        return execution;
    }

    private static Review Write(TourAccess access, Tour tour, List<TourExecution> executions, Review? existingReview, DateTime now) =>
        new ReviewPolicy().Write(access, tour, executions, existingReview, WellKnownUsers.Explorer,
            new Rating(4), "Lepa tura.", [], now);

    private static Review CreateReview(Tour tour) =>
        new(tour.Id, WellKnownUsers.Explorer, new Rating(5), "Odlična tura.", [], DateTime.UtcNow, 50);

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void Tourist_who_has_not_bought_the_tour_cannot_review_it(int freeKeyPoints)
    {
        var tour = CreateTour(10);
        var execution = CreateExecutionPast(tour, 8);

        var writing = () => Write(TourAccess.Trial(freeKeyPoints), tour, [execution], null, execution.LastActivity.AddDays(1));

        writing.Should().Throw<DomainException>();
    }

    [Fact]
    public void Tourist_who_already_reviewed_the_tour_cannot_review_it_again()
    {
        var tour = CreateTour(10);
        var execution = CreateExecutionPast(tour, 8);

        var writing = () => Write(TourAccess.Full(), tour, [execution], CreateReview(tour), execution.LastActivity.AddDays(1));

        writing.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    public void Execution_with_at_most_thirty_five_percent_does_not_allow_a_review(int reachedKeyPoints)
    {
        var tour = CreateTour(20);
        var execution = CreateExecutionPast(tour, reachedKeyPoints);

        var writing = () => Write(TourAccess.Full(), tour, [execution], null, execution.LastActivity.AddDays(1));

        writing.Should().Throw<DomainException>();
    }

    [Fact]
    public void Execution_with_more_than_thirty_five_percent_allows_a_review()
    {
        var tour = CreateTour(20);
        var execution = CreateExecutionPast(tour, 8);

        var review = Write(TourAccess.Full(), tour, [execution], null, execution.LastActivity.AddDays(1));

        review.TourId.Should().Be(tour.Id);
    }

    [Fact]
    public void Earlier_execution_past_thirty_five_percent_allows_a_review_when_the_last_one_is_below()
    {
        var tour = CreateTour(10);
        var earlier = CreateExecutionPast(tour, 8);
        var last = CreateExecutionPast(tour, 1);

        var review = Write(TourAccess.Full(), tour, [earlier, last], null, last.LastActivity.AddDays(1));

        review.TourId.Should().Be(tour.Id);
    }

    [Fact]
    public void Review_is_allowed_exactly_seven_days_after_the_last_activity()
    {
        var tour = CreateTour(10);
        var execution = CreateExecutionPast(tour, 8);

        var review = Write(TourAccess.Full(), tour, [execution], null, execution.LastActivity.AddDays(7));

        review.TourId.Should().Be(tour.Id);
    }

    [Fact]
    public void Review_is_rejected_more_than_seven_days_after_the_last_activity()
    {
        var tour = CreateTour(10);
        var execution = CreateExecutionPast(tour, 8);

        var writing = () => Write(TourAccess.Full(), tour, [execution], null, execution.LastActivity.AddDays(7).AddSeconds(1));

        writing.Should().Throw<DomainException>();
    }

    [Fact]
    public void Tourist_without_an_execution_cannot_review_the_tour()
    {
        var tour = CreateTour(10);

        var writing = () => Write(TourAccess.Full(), tour, [], null, DateTime.UtcNow);

        writing.Should().Throw<DomainException>();
    }

    [Fact]
    public void New_review_keeps_the_highest_completion_among_the_executions()
    {
        var tour = CreateTour(10);
        var earlier = CreateExecutionPast(tour, 8);
        var last = CreateExecutionPast(tour, 4);

        var review = Write(TourAccess.Full(), tour, [earlier, last], null, last.LastActivity.AddDays(1));

        review.CompletionPercentage.Should().Be(80);
    }

    [Fact]
    public void Review_cannot_be_edited_more_than_seven_days_after_the_last_activity()
    {
        var tour = CreateTour(10);
        var execution = CreateExecutionPast(tour, 8);
        var review = CreateReview(tour);

        var editing = () => new ReviewPolicy().Edit(TourAccess.Full(), review, tour, [execution],
            new Rating(2), "Ipak prosečna tura.", [], execution.LastActivity.AddDays(8));

        editing.Should().Throw<DomainException>();
    }
}
