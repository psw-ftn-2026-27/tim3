using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;

namespace Shared.Infrastructure.Email;

internal sealed class SmtpEmailSender : IEmailSender
{
    private readonly SmtpOptions _options;

    public SmtpEmailSender(IOptions<EmailOptions> options)
    {
        _options = options.Value.Smtp;
    }

    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        using var client = new SmtpClient(_options.Host, _options.Port) { EnableSsl = _options.UseTls };
        if (_options.UserName.Length > 0)
        {
            client.Credentials = new NetworkCredential(_options.UserName, _options.Password);
        }

        using var mail = new MailMessage(_options.Sender, message.Recipient, message.Subject, message.Body);
        // SmtpClient does not watch the token while it connects, so the wait itself is cancelled too.
        await client.SendMailAsync(mail, cancellationToken).WaitAsync(cancellationToken);
    }
}
