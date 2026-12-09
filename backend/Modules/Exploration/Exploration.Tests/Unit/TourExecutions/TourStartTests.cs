using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Unit.TourExecutions;

public class TourStartTests
{
    private static readonly Guid TouristId = WellKnownUsers.Explorer;
    private static readonly GeoLocation Position = new(45.2551, 19.8451);

    private static TourExecution CreateActiveExecution() => new(TouristId, Guid.NewGuid(), Position);

    private static TourExecution CreateAbandonedExecution()
    {
        var execution = CreateActiveExecution();
        execution.Abandon();
        return execution;
    }

    [Fact]
    public void Tourist_with_an_active_execution_cannot_start_another_tour()
    {
        var active = CreateActiveExecution();

        var start = () => new TourStart().Start(TouristId, Guid.NewGuid(), Position, [active]);

        start.Should().Throw<DomainException>();
    }

    [Fact]
    public void Tourist_whose_executions_are_all_ended_starts_a_new_one_and_the_old_ones_stay_unchanged()
    {
        var tourId = Guid.NewGuid();
        var first = CreateAbandonedExecution();
        var second = CreateAbandonedExecution();
        var firstEndedAt = first.EndedAt;
        var secondEndedAt = second.EndedAt;

        var execution = new TourStart().Start(TouristId, tourId, Position, [first, second]);

        execution.TouristId.Should().Be(TouristId);
        execution.TourId.Should().Be(tourId);
        execution.Status.Should().Be(TourExecutionStatus.Active);
        execution.StartPosition.Should().Be(Position);
        execution.EndedAt.Should().BeNull();
        execution.Id.Should().NotBe(first.Id).And.NotBe(second.Id);
        first.Status.Should().Be(TourExecutionStatus.Abandoned);
        first.EndedAt.Should().Be(firstEndedAt);
        second.Status.Should().Be(TourExecutionStatus.Abandoned);
        second.EndedAt.Should().Be(secondEndedAt);
    }
}
