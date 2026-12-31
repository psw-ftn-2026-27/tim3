using System.Collections.Concurrent;
using Notifications.Contracts;

namespace Games.Tests.Integration;

// Stands in for Notifications at the contract boundary and remembers what Games sent, so the tests can check it
// without another module's database. The base test class clears it before every test.
public sealed class FakeNotificationsApi : INotificationsApi
{
    private readonly ConcurrentQueue<SentNotification> _sent = new();

    public IReadOnlyCollection<SentNotification> Sent => _sent;

    public Task SendAsync(Guid recipientId, string typeKey, string title, string text, string? link = null)
    {
        _sent.Enqueue(new SentNotification(recipientId, typeKey, link));
        return Task.CompletedTask;
    }

    public void CloseConnections(Guid userId) => throw new NotSupportedException();

    public void Clear() => _sent.Clear();
}

public sealed record SentNotification(Guid RecipientId, string TypeKey, string? Link);
