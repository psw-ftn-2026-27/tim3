using FluentAssertions;
using Games.Domain.Locations;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.Locations;

public class PositionTests
{
    private static readonly Location SomeLocation = new(45.2517, 19.8616);
    private static readonly DateTime Now = new(2026, 11, 1, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Position_exactly_as_old_as_allowed_is_fresh()
    {
        var position = new Position(SomeLocation, Now - Position.MaxAge);

        var check = () => position.EnsureFresh(Now);

        check.Should().NotThrow();
    }

    [Fact]
    public void Position_older_than_allowed_is_not_fresh()
    {
        var position = new Position(SomeLocation, Now - Position.MaxAge - TimeSpan.FromSeconds(1));

        var check = () => position.EnsureFresh(Now);

        check.Should().Throw<DomainException>();
    }
}
