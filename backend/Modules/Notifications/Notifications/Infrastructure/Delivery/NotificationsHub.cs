using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Notifications.Infrastructure.Delivery;

// The connection only goes from the server to the client, so the hub has no methods the
// client calls. SignalR opens and closes connections; only a valid token gets one (P2).
// Public because Host.Api maps it to its address.
[Authorize]
public sealed class NotificationsHub : Hub
{
}
