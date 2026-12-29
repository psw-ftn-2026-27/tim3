using System.Collections.Concurrent;
using Microsoft.AspNetCore.SignalR;
using Notifications.Core;

namespace Notifications.Infrastructure.Delivery;

// SignalR can send to all connections of a user but cannot close them, so the hub records each one
// here. Kept in the memory of one server instance, like the connections themselves; the dictionary is
// concurrent because connections open and close at the same time.
// Public because the constructor of the public NotificationsHub takes it.
public sealed class OpenConnections : IOpenConnections
{
    private readonly ConcurrentDictionary<string, HubCallerContext> _connections = new();

    public void Add(HubCallerContext connection)
    {
        _connections[connection.ConnectionId] = connection;
    }

    public void Remove(HubCallerContext connection)
    {
        _connections.TryRemove(connection.ConnectionId, out _);
    }

    // An aborted connection leaves the dictionary through the hub, like any other that closes.
    public void CloseAll(Guid userId)
    {
        foreach (var connection in _connections.Values.Where(open => open.UserIdentifier == userId.ToString()))
        {
            connection.Abort();
        }
    }
}
