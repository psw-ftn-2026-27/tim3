namespace Shared.Infrastructure.Email;

// Delivers one message now and throws when it cannot. Modules never call it: they put the
// message in EmailQueue, and EmailSendingService calls this port and repeats a failed attempt.
public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken);
}
