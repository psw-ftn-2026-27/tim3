using System.Threading.Channels;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Shared.Infrastructure.Email;

// Messages waiting to be sent, in the memory of this server: those still waiting when the server
// stops are lost. Use it only for a message the user can ask for again.
public sealed class EmailQueue
{
    private readonly Channel<EmailMessage> _messages;
    private readonly ILogger<EmailQueue> _logger;

    public EmailQueue(IOptions<EmailOptions> options, ILogger<EmailQueue> logger)
    {
        _messages = Channel.CreateBounded<EmailMessage>(options.Value.QueueCapacity);
        _logger = logger;
    }

    // Returns at once. A full queue drops the message instead of failing the request, so the
    // answer to a password reset request never shows whether a message was written.
    public void Enqueue(EmailMessage message)
    {
        if (!_messages.Writer.TryWrite(message))
        {
            _logger.LogError("The email queue is full; the message \"{Subject}\" was dropped.", message.Subject);
        }
    }

    internal IAsyncEnumerable<EmailMessage> ReadAllAsync(CancellationToken cancellationToken)
    {
        return _messages.Reader.ReadAllAsync(cancellationToken);
    }
}
