using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Notifications.Infrastructure.Delivery;

// The connection only goes from the server to the client, so the hub has no methods the
// client calls. SignalR opens and closes connections; only a valid token gets one. The hub only
// records which are open, so that all connections of a user can be closed on request.
// Public because Host.Api maps it to its address.
[Authorize]
public sealed class NotificationsHub : Hub
{
    private readonly OpenConnections _openConnections;

    public NotificationsHub(OpenConnections openConnections)
    {
        _openConnections = openConnections;
    }

    public override Task OnConnectedAsync()
    {
        _openConnections.Add(Context);
        return Task.CompletedTask;
    }

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        _openConnections.Remove(Context);
        return Task.CompletedTask;
    }
}
