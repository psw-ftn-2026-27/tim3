using System.Collections.Concurrent;
using Shared.Infrastructure.Email;

namespace Identity.Tests.Integration;

// Keeps every message instead of sending it. Messages arrive from the background, after the
// request has been answered, and in the order in which they were put in the queue.
public sealed class FakeEmailSender : IEmailSender
{
    private static readonly TimeSpan LongestWait = TimeSpan.FromSeconds(5);

    private readonly ConcurrentQueue<EmailMessage> _sent = new();

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        _sent.Enqueue(message);
        return Task.CompletedTask;
    }

    public List<EmailMessage> SentTo(string recipient)
    {
        return _sent.Where(message => message.Recipient == recipient).ToList();
    }

    public async Task<EmailMessage> WaitForMessageToAsync(string recipient)
    {
        var deadline = DateTime.UtcNow + LongestWait;
        while (DateTime.UtcNow < deadline)
        {
            if (SentTo(recipient).LastOrDefault() is { } message)
            {
                return message;
            }
            await Task.Delay(10);
        }
        throw new TimeoutException($"No message reached {recipient}.");
    }

    public void Clear()
    {
        _sent.Clear();
    }
}
