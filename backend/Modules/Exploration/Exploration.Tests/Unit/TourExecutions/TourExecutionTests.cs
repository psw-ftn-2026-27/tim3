using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Unit.TourExecutions;

public class TourExecutionTests
{
    private static TourExecution CreateActiveExecution() =>
        new(WellKnownUsers.Explorer, Guid.NewGuid(), new GeoLocation(45.2551, 19.8451));

    [Fact]
    public void Abandoned_execution_is_no_longer_active_and_has_an_end_time()
    {
        var execution = CreateActiveExecution();

        execution.Abandon();

        execution.Status.Should().Be(TourExecutionStatus.Abandoned);
        execution.EndedAt.Should().NotBeNull();
    }

    [Fact]
    public void Execution_that_is_not_active_cannot_be_abandoned()
    {
        var execution = CreateActiveExecution();
        execution.Abandon();

        var abandoning = () => execution.Abandon();

        abandoning.Should().Throw<DomainException>();
    }

    [Fact]
    public void Key_point_reached_twice_counts_once_in_the_completion()
    {
        var execution = CreateActiveExecution();
        var keyPointId = Guid.NewGuid();
        execution.ReachKeyPoint(keyPointId, false);
        execution.ReachKeyPoint(keyPointId, false);

        var completion = execution.CompletionPercentage(4);

        completion.Should().Be(25);
    }

    [Fact]
    public void Completion_of_a_tour_without_key_points_is_zero()
    {
        var execution = CreateActiveExecution();

        var completion = execution.CompletionPercentage(0);

        completion.Should().Be(0);
    }
}
