using System.Collections.Concurrent;
using Notifications.Core;
using Notifications.Core.Notifications;
using Shared.Tests;

namespace Chats.Tests.Integration;

public sealed record NotificationDelivery(Guid RecipientId, NotificationDto Notification);

public sealed class FakeNotificationDelivery : INotificationDelivery
{
    // Isporuka ovom primaocu ne uspe, kao kada pravi adapter baci grešku.
    public static readonly Guid UnreachableRecipient = WellKnownUsers.FourthExplorer;

    private readonly ConcurrentQueue<NotificationDelivery> _deliveries = new();

    // Isporuke su ono što bi primalac video u otvorenoj vezi; testovi ih porede pre i posle zahteva.
    public IReadOnlyList<NotificationDelivery> Deliveries => _deliveries.ToArray();

    public Task DeliverAsync(Guid recipientId, NotificationDto notification)
    {
        if (recipientId == UnreachableRecipient)
        {
            throw new InvalidOperationException("The notification could not be delivered.");
        }

        _deliveries.Enqueue(new NotificationDelivery(recipientId, notification));
        return Task.CompletedTask;
    }
}
