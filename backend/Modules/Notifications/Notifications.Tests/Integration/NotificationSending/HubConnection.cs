using System.Net.WebSockets;
using System.Text;

namespace Notifications.Tests.Integration.NotificationSending;

// One open connection to the hub, over the test server's own WebSocket client: no SignalR client
// library is referenced, so the few messages of its JSON protocol are written here.
internal sealed class HubConnection : IDisposable
{
    private const char EndOfMessage = '\u001e';

    private readonly WebSocket _socket;

    private HubConnection(WebSocket socket)
    {
        _socket = socket;
    }

    // Returns when the hub has accepted the connection: it answers a call only after that.
    public static async Task<HubConnection> OpenAsync(NotificationsApiFactory factory, Guid userId)
    {
        var token = factory.CreateAccessToken(userId, "explorer");
        var address = new Uri(factory.Server.BaseAddress, $"/hubs/notifications?access_token={token}");
        var connection = new HubConnection(
            await factory.Server.CreateWebSocketClient().ConnectAsync(address, CancellationToken.None));

        await connection.SendAsync("""{"protocol":"json","version":1}""");
        await connection.ReceiveAsync();
        await connection.AnswersAsync();
        return connection;
    }

    // The hub has no methods, so it answers any call with an error; a closed connection does not answer.
    public async Task<bool> AnswersAsync()
    {
        await SendAsync("""{"type":1,"invocationId":"1","target":"Unknown","arguments":[]}""");
        return (await ReceiveAsync())?.Contains("\"invocationId\":\"1\"") ?? false;
    }

    // The last message before the server closed the connection.
    public async Task<string?> ReceiveUntilClosedAsync()
    {
        string? last = null;
        while (await ReceiveAsync() is { } message)
        {
            last = message;
        }
        return last;
    }

    public void Dispose()
    {
        _socket.Dispose();
    }

    private Task SendAsync(string message)
    {
        return _socket.SendAsync(
            Encoding.UTF8.GetBytes(message + EndOfMessage), WebSocketMessageType.Text, true, CancellationToken.None);
    }

    // Empty when the server has closed the connection.
    private async Task<string?> ReceiveAsync()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var buffer = new byte[4096];
        var result = await _socket.ReceiveAsync(buffer, timeout.Token);
        return result.MessageType == WebSocketMessageType.Close
            ? null
            : Encoding.UTF8.GetString(buffer, 0, result.Count);
    }
}
