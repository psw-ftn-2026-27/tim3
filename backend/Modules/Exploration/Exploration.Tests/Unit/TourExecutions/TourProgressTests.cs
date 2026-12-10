using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Unit.TourExecutions;

public class TourProgressTests
{
    // Three key points along one meridian, about 1.1 km apart, so distances in metres are easy to reason about.
    private static readonly GeoLocation First = new(45.2500, 19.8500);
    private static readonly GeoLocation Second = new(45.2600, 19.8500);
    private static readonly GeoLocation Last = new(45.2700, 19.8500);

    // A degree of latitude is about 111 195 metres on the sphere the distance is computed on.
    private static GeoLocation NorthOf(GeoLocation location, double metres) =>
        new(location.Latitude + metres / 111_195, location.Longitude);

    private static Tour CreateTour()
    {
        var tour = new Tour(WellKnownUsers.Explorer, "Tura", "Opis ture.", TourDifficulty.Easy, ["grad"], new GroupSize(1, 5));
        tour.DefineKeyPoints(
        [
            new KeyPoint("Prva", "Prva tačka.", "/api/media/images/prva.png", First, "Prva tajna.", true),
            new KeyPoint("Druga", "Druga tačka.", "/api/media/images/druga.png", Second, "Druga tajna.", false),
            new KeyPoint("Poslednja", "Poslednja tačka.", "/api/media/images/poslednja.png", Last, "Poslednja tajna.", false)
        ], new TourLength(2.2, false));
        return tour;
    }

    private static TourExecution CreateExecution(Tour tour) => new(WellKnownUsers.Explorer, tour.Id, First);

    [Fact]
    public void Position_near_a_key_point_that_is_not_the_next_one_reaches_nothing()
    {
        var tour = CreateTour();
        var execution = CreateExecution(tour);

        new TourProgress().Check(execution, tour, Second);

        execution.Completions.Should().BeEmpty();
        execution.Status.Should().Be(TourExecutionStatus.Active);
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(49, true)]
    [InlineData(51, false)]
    [InlineData(500, false)]
    public void Next_key_point_is_reached_only_within_fifty_metres(double metres, bool reached)
    {
        var tour = CreateTour();
        var execution = CreateExecution(tour);
        var next = tour.KeyPoints.Single(keyPoint => keyPoint.Order == 1);

        new TourProgress().Check(execution, tour, NorthOf(First, metres));

        execution.Completions.Any(completion => completion.KeyPointId == next.Id).Should().Be(reached);
    }

    [Fact]
    public void Reaching_the_last_key_point_completes_the_execution_with_an_end_time()
    {
        var tour = CreateTour();
        var execution = CreateExecution(tour);
        var progress = new TourProgress();
        progress.Check(execution, tour, First);
        progress.Check(execution, tour, Second);

        progress.Check(execution, tour, Last);

        execution.Status.Should().Be(TourExecutionStatus.Completed);
        execution.EndedAt.Should().NotBeNull();
        execution.Completions.Select(completion => completion.KeyPointId)
            .Should().Equal(tour.KeyPoints.OrderBy(keyPoint => keyPoint.Order).Select(keyPoint => keyPoint.Id));
    }

    [Fact]
    public void Execution_that_is_not_active_cannot_be_checked()
    {
        var tour = CreateTour();
        var execution = CreateExecution(tour);
        execution.Abandon();

        var checking = () => new TourProgress().Check(execution, tour, First);

        checking.Should().Throw<DomainException>();
        execution.Completions.Should().BeEmpty();
    }
}
