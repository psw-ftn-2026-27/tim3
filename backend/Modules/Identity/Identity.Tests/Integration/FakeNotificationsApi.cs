using Notifications.Contracts;
using Shared.Tests;

namespace Identity.Tests.Integration;

// Stands in for Notifications at the contract boundary. Remembers whose connections it was asked to
// close, because the consequence is in the other module. One instance serves all tests, so they
// compare with values read in Arrange.
public sealed class FakeNotificationsApi : INotificationsApi
{
    // Closing the connections of this user fails, as when Notifications throws an error.
    public static readonly Guid UnreachableUser = WellKnownUsers.SecondExplorer;

    public List<Guid> ClosedConnections { get; } = [];

    public void CloseConnections(Guid userId)
    {
        if (userId == UnreachableUser)
        {
            throw new InvalidOperationException("The connections could not be closed.");
        }

        ClosedConnections.Add(userId);
    }

    // Identity sends no notifications.
    public Task SendAsync(Guid recipientId, string typeKey, string title, string text, string? link = null) =>
        throw new NotSupportedException();
}
