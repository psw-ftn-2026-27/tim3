using FluentAssertions;
using Notifications.Core.Notifications;
using Shared.Domain.Exceptions;
using Xunit;

namespace Notifications.Tests.Unit;

public class NotificationTypeRegistryTests
{
    [Fact]
    public void Type_key_that_is_not_registered_is_rejected()
    {
        var resolving = () => NotificationTypeRegistry.Resolve("chats.unknown-event");

        resolving.Should().Throw<DomainException>();
    }
}
