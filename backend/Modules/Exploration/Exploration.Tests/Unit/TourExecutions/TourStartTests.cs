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

    [Fact]
    public void Tourist_with_an_active_execution_cannot_start_another_tour()
    {
        var active = new TourExecution(TouristId, Guid.NewGuid(), Position);

        var start = () => new TourStart().Start(TouristId, Guid.NewGuid(), Position, active, TourAccess.Full());

        start.Should().Throw<DomainException>();
    }

    [Fact]
    public void Tourist_without_an_active_execution_starts_a_new_one()
    {
        var tourId = Guid.NewGuid();

        var execution = new TourStart().Start(TouristId, tourId, Position, null, TourAccess.Full());

        execution.TouristId.Should().Be(TouristId);
        execution.TourId.Should().Be(tourId);
        execution.Status.Should().Be(TourExecutionStatus.Active);
        execution.StartPosition.Should().Be(Position);
        execution.EndedAt.Should().BeNull();
    }

    [Fact]
    public void Tourist_without_access_cannot_start_a_tour()
    {
        var start = () => new TourStart().Start(TouristId, Guid.NewGuid(), Position, null, TourAccess.None());

        start.Should().Throw<DomainException>();
    }

    [Fact]
    public void Tourist_on_a_trial_starts_a_tour()
    {
        var tourId = Guid.NewGuid();

        var execution = new TourStart().Start(TouristId, tourId, Position, null, TourAccess.Trial(2));

        execution.TourId.Should().Be(tourId);
        execution.Status.Should().Be(TourExecutionStatus.Active);
    }
}
